using Microsoft.EntityFrameworkCore;
using OrdersService.Data;
using OrdersService.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<RabbitSettings>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddDbContext<OrdersStore>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("OrdersDb")));

builder.Services.AddHostedService<OrdersOutboxPump>();
builder.Services.AddHostedService<ChargeResultConsumer>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersStore>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
