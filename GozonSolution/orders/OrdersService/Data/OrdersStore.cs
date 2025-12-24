using Microsoft.EntityFrameworkCore;
using OrdersService.Domain;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace OrdersService.Data;

public sealed class OrdersStore : DbContext
{
    public OrdersStore(DbContextOptions<OrdersStore> opt) : base(opt) { }

    public DbSet<OrderTicket> Tickets => Set<OrderTicket>();
    public DbSet<TxOutboxRow> DispatchBox => Set<TxOutboxRow>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<OrderTicket>().HasKey(x => x.TicketId);
        b.Entity<OrderTicket>().HasIndex(x => new { x.CustomerId, x.CreatedUtc });

        b.Entity<TxOutboxRow>().HasKey(x => x.RowId);
        b.Entity<TxOutboxRow>().HasIndex(x => x.SentUtc);
    }
}
