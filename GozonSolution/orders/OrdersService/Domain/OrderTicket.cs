namespace OrdersService.Domain;

public enum TicketState { NEW, FINISHED, CANCELLED }

public sealed class OrderTicket
{
    public Guid TicketId { get; set; }
    public string CustomerId { get; set; } = default!;
    public decimal TotalToPay { get; set; }
    public string Notes { get; set; } = "";
    public TicketState State { get; set; } = TicketState.NEW;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
