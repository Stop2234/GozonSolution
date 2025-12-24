namespace PaymentsService.Messaging;

public sealed class RabbitSettings
{
    public string Host { get; set; } = "localhost";
    public string User { get; set; } = "guest";
    public string Pass { get; set; } = "guest";
    public string QueueChargeRequests { get; set; } = "q.charge.requests";
    public string QueueChargeResults { get; set; } = "q.charge.results";
}
