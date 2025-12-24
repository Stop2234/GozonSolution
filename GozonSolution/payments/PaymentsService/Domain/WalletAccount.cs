namespace PaymentsService.Domain;

public sealed class WalletAccount
{
    public Guid WalletId { get; set; }
    public string CustomerId { get; set; } = default!;
    public decimal Balance { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
