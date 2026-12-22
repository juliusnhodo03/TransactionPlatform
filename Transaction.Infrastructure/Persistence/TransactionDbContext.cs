using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using Transaction.Infrastructure.Entities;

namespace Transaction.Infrastructure.Persistence;

public sealed class TransactionDbContext(
    DbContextOptions<TransactionDbContext> options)
    : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<LedgerTransaction> Transactions =>
        Set<LedgerTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(TransactionDbContext).Assembly);
    }
}