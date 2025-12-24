using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using OrdersService.Data;
using OrdersService.Domain;
using Shared.Contracts;

namespace OrdersService.Messaging;

public sealed class ChargeResultConsumer : BackgroundService
{
    private readonly IServiceProvider _scopeFactory;
    private readonly RabbitSettings _mq;

    public ChargeResultConsumer(IServiceProvider scopeFactory, IOptions<RabbitSettings> mq)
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

        ch.QueueDeclare(_mq.QueueChargeResults, durable: true, exclusive: false, autoDelete: false);
        ch.BasicQos(0, 10, false);

        var consumer = new AsyncEventingBasicConsumer(ch);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var raw = Encoding.UTF8.GetString(ea.Body.ToArray());
                var evt = JsonSerializer.Deserialize<ChargeOrderResult>(raw)!;

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<OrdersStore>();

                var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.TicketId == evt.OrderId, stoppingToken);
                if (ticket != null)
                    ticket.State = evt.Paid ? TicketState.FINISHED : TicketState.CANCELLED;

                await db.SaveChangesAsync(stoppingToken);
                ch.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ChargeResultConsumer] {ex.Message}");
                ch.BasicNack(ea.DeliveryTag, false, requeue: true);
            }
        };

        ch.BasicConsume(_mq.QueueChargeResults, autoAck: false, consumer: consumer);
        return Task.CompletedTask;
    }
}
