namespace PaymentsService.Domain;

public sealed class InboxStamp
{
    public Guid EnvelopeId { get; set; }     
    public DateTime SeenUtc { get; set; }
    public DateTime? DoneUtc { get; set; }
}
