using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaymentsService.Data;
using PaymentsService.Domain;

namespace PaymentsService.Controllers;

[ApiController]
[Route("payments/wallets")]
public sealed class WalletsApiController : ControllerBase
{
    private readonly PaymentsStore _store;
    public WalletsApiController(PaymentsStore store) => _store = store;

    public sealed record CreateWalletDto(string CustomerId);
    public sealed record TopUpDto(decimal Amount);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateWalletDto dto, CancellationToken ct)
    {
        var exists = await _store.Wallets.AnyAsync(x => x.CustomerId == dto.CustomerId, ct);
        if (exists) return Conflict("Wallet already exists for this customer");

        var w = new WalletAccount { WalletId = Guid.NewGuid(), CustomerId = dto.CustomerId, Balance = 0m };
        _store.Wallets.Add(w);
        await _store.SaveChangesAsync(ct);

        return Ok(new { w.CustomerId, w.Balance });
    }

    [HttpPost("{customerId}/topup")]
    public async Task<IActionResult> TopUp(string customerId, [FromBody] TopUpDto dto, CancellationToken ct)
    {
        if (dto.Amount <= 0) return BadRequest("Amount must be > 0");

        var changed = await _store.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE ""Wallets""
            SET ""Balance"" = ""Balance"" + {dto.Amount}
            WHERE ""CustomerId"" = {customerId};
        ", ct);

        if (changed == 0) return NotFound("Wallet not found");
        return Ok("OK");
    }

    [HttpGet("{customerId}/balance")]
    public async Task<IActionResult> Balance(string customerId, CancellationToken ct)
    {
        var w = await _store.Wallets.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == customerId, ct);
        if (w is null) return NotFound("Wallet not found");
        return Ok(new { w.CustomerId, w.Balance });
    }
}
