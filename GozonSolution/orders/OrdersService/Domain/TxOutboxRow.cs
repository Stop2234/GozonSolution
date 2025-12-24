namespace OrdersService.Domain
{
    public sealed class TxOutboxRow
    {
        public Guid RowId { get; set; }
        public DateTime BornUtc { get; set; }
        public string Kind { get; set; } = default!;
        public string JsonBody { get; set; } = default!;
        public DateTime? SentUtc { get; set; }
        public int Attempts { get; set; }
        public string? LastFailure { get; set; }
    }
}
