using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using PaymentsService.Data;

namespace PaymentsService.Messaging;

public sealed class PaymentsOutboxPump : BackgroundService
{
    private readonly IServiceProvider _scopeFactory;
    private readonly RabbitSettings _mq;

    public PaymentsOutboxPump(IServiceProvider scopeFactory, IOptions<RabbitSettings> mq)
    {
        _scopeFactory = scopeFactory;
        _mq = mq.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cf = new ConnectionFactory
        {
            HostName = _mq.Host,
            UserName = _mq.User,
            Password = _mq.Pass,
            DispatchConsumersAsync = true
        };

        using var conn = cf.CreateConnection();
        using var ch = conn.CreateModel();

        ch.QueueDeclare(_mq.QueueChargeResults, durable: true, exclusive: false, autoDelete: false);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<PaymentsStore>();

                var pack = await db.DispatchBox
                    .Where(x => x.SentUtc == null)
                    .OrderBy(x => x.BornUtc)
                    .Take(25)
                    .ToListAsync(stoppingToken);

                foreach (var row in pack)
                {
                    var bytes = Encoding.UTF8.GetBytes(row.JsonBody);
                    var props = ch.CreateBasicProperties();
                    props.Persistent = true;
                    props.MessageId = row.RowId.ToString();

                    ch.BasicPublish("", _mq.QueueChargeResults, props, bytes);
                    row.SentUtc = DateTime.UtcNow;
                }

                if (pack.Count > 0)
                    await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PaymentsOutboxPump] {ex.Message}");
            }

            await Task.Delay(1000, stoppingToken);
        }
    }
}
