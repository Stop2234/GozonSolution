using Microsoft.EntityFrameworkCore;
using PaymentsService.Data;
using PaymentsService.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<RabbitSettings>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddDbContext<PaymentsStore>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("PaymentsDb")));

builder.Services.AddHostedService<ChargeRequestConsumer>();
builder.Services.AddHostedService<PaymentsOutboxPump>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsStore>();
    db.Database.Migrate();
}

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
