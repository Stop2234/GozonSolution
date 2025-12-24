using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using OrdersService.Data;

namespace OrdersService.Messaging;

public sealed class OrdersOutboxPump : BackgroundService
{
    private readonly IServiceProvider _scopeFactory;
    private readonly RabbitSettings _mq;

    public OrdersOutboxPump(IServiceProvider scopeFactory, IOptions<RabbitSettings> mq)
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

        ch.QueueDeclare(_mq.QueueChargeRequests, durable: true, exclusive: false, autoDelete: false);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<OrdersStore>();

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

                    ch.BasicPublish(exchange: "", routingKey: _mq.QueueChargeRequests, basicProperties: props, body: bytes);
                    row.SentUtc = DateTime.UtcNow;
                    row.LastFailure = null;
                }

                if (pack.Count > 0)
                    await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[OrdersOutboxPump] {ex.Message}");
            }

            await Task.Delay(1000, stoppingToken);
        }
    }
}
