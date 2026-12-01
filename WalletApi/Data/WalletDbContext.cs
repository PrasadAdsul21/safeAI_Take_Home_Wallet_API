using Microsoft.EntityFrameworkCore;
using WalletApi.Models;

namespace WalletApi.Data;

public sealed class WalletDbContext : DbContext
{
    public WalletDbContext(DbContextOptions<WalletDbContext> options) : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transfer> Transfers => Set<Transfer>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts", t =>
                t.HasCheckConstraint("CK_Accounts_Balance_NonNegative", "Balance >= 0"));
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id).HasMaxLength(64).IsRequired();
            entity.Property(a => a.Balance).IsRequired();
            entity.Property(a => a.CreatedAtUtc).IsRequired();
            entity.Property(a => a.UpdatedAtUtc).IsRequired();
        });

        modelBuilder.Entity<Transfer>(entity =>
        {
            entity.ToTable("Transfers", t =>
            {
                t.HasCheckConstraint("CK_Transfers_Amount_Positive", "Amount > 0");
                t.HasCheckConstraint("CK_Transfers_Different_Accounts", "FromAccountId <> ToAccountId");
            });
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Id).HasMaxLength(64).IsRequired();
            entity.Property(t => t.FromAccountId).HasMaxLength(64).IsRequired();
            entity.Property(t => t.ToAccountId).HasMaxLength(64).IsRequired();
            entity.Property(t => t.Amount).IsRequired();
            entity.Property(t => t.CreatedAtUtc).IsRequired();
            entity.HasIndex(t => t.FromAccountId);
            entity.HasIndex(t => t.ToAccountId);
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.ToTable("IdempotencyRecords");
            entity.HasKey(r => r.IdempotencyKey);
            entity.Property(r => r.IdempotencyKey).HasMaxLength(128).IsRequired();
            entity.Property(r => r.RequestHash).HasMaxLength(64).IsRequired();
            entity.Property(r => r.StatusCode).IsRequired();
            entity.Property(r => r.ResponseBody).IsRequired();
            entity.Property(r => r.CreatedAtUtc).IsRequired();
        });
    }
}
