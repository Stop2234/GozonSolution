using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersService.Data;
using OrdersService.Domain;
using Shared.Contracts;

namespace OrdersService.Controllers;

[ApiController]
[Route("orders")]
public sealed class OrdersApiController : ControllerBase
{
    private readonly OrdersStore _store;
    public OrdersApiController(OrdersStore store) => _store = store;

    public sealed record CreateTicketDto(string CustomerId, decimal Amount, string Notes);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTicketDto dto, CancellationToken ct)
    {
        if (dto.Amount <= 0) return BadRequest("Amount must be > 0");

        var ticket = new OrderTicket
        {
            TicketId = Guid.NewGuid(),
            CustomerId = dto.CustomerId,
            TotalToPay = dto.Amount,
            Notes = dto.Notes,
            State = TicketState.NEW,
            CreatedUtc = DateTime.UtcNow
        };

        await using var tx = await _store.Database.BeginTransactionAsync(ct);

        _store.Tickets.Add(ticket);

        var evt = new ChargeOrderRequested(
            EnvelopeId: Guid.NewGuid(),
            OrderId: ticket.TicketId,
            CustomerId: ticket.CustomerId,
            ChargeAmount: ticket.TotalToPay,
            CreatedUtc: DateTime.UtcNow
        );

        _store.DispatchBox.Add(new TxOutboxRow
        {
            RowId = Guid.NewGuid(),
            BornUtc = DateTime.UtcNow,
            Kind = nameof(ChargeOrderRequested),
            JsonBody = JsonSerializer.Serialize(evt),
            SentUtc = null,
            Attempts = 0
        });

        await _store.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Ok(new { orderId = ticket.TicketId, state = ticket.State.ToString() });
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string customerId, CancellationToken ct)
    {
        var items = await _store.Tickets.AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedUtc)
            .Select(x => new { x.TicketId, x.TotalToPay, x.Notes, state = x.State.ToString(), x.CreatedUtc })
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{orderId:guid}")]
    public async Task<IActionResult> Get(Guid orderId, CancellationToken ct)
    {
        var x = await _store.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.TicketId == orderId, ct);
        if (x is null) return NotFound();
        return Ok(new { x.TicketId, x.CustomerId, x.TotalToPay, x.Notes, state = x.State.ToString(), x.CreatedUtc });
    }
}
