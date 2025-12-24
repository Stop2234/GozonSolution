using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using PaymentsService.Data;
using PaymentsService.Domain;
using Shared.Contracts;

namespace PaymentsService.Messaging;

public sealed class ChargeRequestConsumer : BackgroundService
{
    private readonly IServiceProvider _scopeFactory;
    private readonly RabbitSettings _mq;

    public ChargeRequestConsumer(IServiceProvider scopeFactory, IOptions<RabbitSettings> mq)
    {
        _scopeFactory = scopeFactory;
        _mq = mq.Value;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cf = new ConnectionFactory
        {
            HostName = _mq.Host,
            UserName = _mq.User,
            Password = _mq.Pass,
            DispatchConsumersAsync = true
        };

        var conn = cf.CreateConnection();
        var ch = conn.CreateModel();

        ch.QueueDeclare(queue: _mq.QueueChargeRequests, durable: true, exclusive: false, autoDelete: false);
        ch.BasicQos(prefetchSize: 0, prefetchCount: 10, global: false);

        var consumer = new AsyncEventingBasicConsumer(ch);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var raw = Encoding.UTF8.GetString(ea.Body.ToArray());
                var cmd = JsonSerializer.Deserialize<ChargeOrderRequested>(raw);

                if (cmd is null)
                {
                    ch.BasicAck(ea.DeliveryTag, multiple: false);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<PaymentsStore>();

                await using var tx = await db.Database.BeginTransactionAsync(stoppingToken);

                var alreadySeen = await db.Inbox.AnyAsync(x => x.EnvelopeId == cmd.EnvelopeId, stoppingToken);
                if (alreadySeen)
                {
                    await tx.RollbackAsync(stoppingToken);
                    ch.BasicAck(ea.DeliveryTag, multiple: false);
                    return;
                }

                var inboxStamp = new InboxStamp
                {
                    EnvelopeId = cmd.EnvelopeId,
                    SeenUtc = DateTime.UtcNow,
                    DoneUtc = null
                };
                db.Inbox.Add(inboxStamp);

                var changed = await db.Database.ExecuteSqlInterpolatedAsync($@"
                    UPDATE ""Wallets""
                    SET ""Balance"" = ""Balance"" - {cmd.ChargeAmount}
                    WHERE ""CustomerId"" = {cmd.CustomerId} AND ""Balance"" >= {cmd.ChargeAmount};
                ", stoppingToken);

                bool ok = changed > 0;
                string? cause = null;

                if (!ok)
                {
                    var hasWallet = await db.Wallets.AnyAsync(x => x.CustomerId == cmd.CustomerId, stoppingToken);
                    cause = hasWallet ? "Not enough money" : "Wallet not found";
                }

                var evt = new ChargeOrderResult(
                    EnvelopeId: Guid.NewGuid(),
                    OrderId: cmd.OrderId,
                    CustomerId: cmd.CustomerId,
                    Paid: ok,
                    RejectReason: cause,
                    CreatedUtc: DateTime.UtcNow
                );

                db.DispatchBox.Add(new TxOutboxRow
                {
                    RowId = Guid.NewGuid(),
                    BornUtc = DateTime.UtcNow,
                    Kind = nameof(ChargeOrderResult),
                    JsonBody = JsonSerializer.Serialize(evt),
                    SentUtc = null,
                    Attempts = 0,
                    LastFailure = null
                });

                inboxStamp.DoneUtc = DateTime.UtcNow;

                await db.SaveChangesAsync(stoppingToken);
                await tx.CommitAsync(stoppingToken);

                ch.BasicAck(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChargeRequestConsumer] {ex.Message}");
      
                ch.BasicNack(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        ch.BasicConsume(queue: _mq.QueueChargeRequests, autoAck: false, consumer: consumer);
        return Task.CompletedTask;
    }
}
