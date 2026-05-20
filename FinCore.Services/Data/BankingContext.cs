using Microsoft.EntityFrameworkCore;
using FinCore.Services.Models;

namespace FinCore.Services.Data
{
    // EF Core DbContext for banking accounts and transactions.
    public class BankingContext : DbContext
    {
        public BankingContext(DbContextOptions<BankingContext> options)
            : base(options)
        {
        }

        public DbSet<Account> Accounts { get; set; } = null!;
        public DbSet<Transaction> Transactions { get; set; } = null!;

        // Configures entity relationships and indexes for the banking model.
        // Configures entity relationships and indexes for the banking model.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasKey(a => a.AccountId);

                entity.HasMany(a => a.Transactions)
                      .WithOne(t => t.Account)
                      .HasForeignKey(t => t.AccountId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.HasKey(t => t.TransactionId);
                entity.HasIndex(t => t.AccountId).HasDatabaseName("IX_Transactions_AccountId");
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
