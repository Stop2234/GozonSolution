using Microsoft.EntityFrameworkCore;
using PaymentsService.Domain;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace PaymentsService.Data;

public sealed class PaymentsStore : DbContext
{
    public PaymentsStore(DbContextOptions<PaymentsStore> opt) : base(opt) { }

    public DbSet<WalletAccount> Wallets => Set<WalletAccount>();
    public DbSet<InboxStamp> Inbox => Set<InboxStamp>();
    public DbSet<TxOutboxRow> DispatchBox => Set<TxOutboxRow>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<WalletAccount>().HasKey(x => x.WalletId);
        b.Entity<WalletAccount>().HasIndex(x => x.CustomerId).IsUnique();

        b.Entity<InboxStamp>().HasKey(x => x.EnvelopeId);

        b.Entity<TxOutboxRow>().HasKey(x => x.RowId);
        b.Entity<TxOutboxRow>().HasIndex(x => x.SentUtc);
    }
}
