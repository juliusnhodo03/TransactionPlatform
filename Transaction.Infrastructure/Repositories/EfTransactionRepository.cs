using Microsoft.EntityFrameworkCore;
using Transaction.Application.DTOs;
using Transaction.Application.Interfaces;
using Transaction.Domain.Entities;
using Transaction.Infrastructure.Persistence;

namespace Transaction.Infrastructure.Repositories;

public sealed class EfTransactionRepository(
    TransactionDbContext dbContext)
    : ITransactionRepository
{
    public Task<LedgerTransaction?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public Task<LedgerTransaction?> GetByIdempotencyKeyAsync(
        Guid accountId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        return dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.AccountId == accountId &&
                     x.IdempotencyKey == idempotencyKey,
                cancellationToken);
    }

    public Task<bool> AccountExistsAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        return dbContext.Accounts.AnyAsync(
            x => x.Id == accountId,
            cancellationToken);
    }

    public async Task AddAsync(
        LedgerTransaction transaction,
        CancellationToken cancellationToken)
    {
        await dbContext.Transactions.AddAsync(
            transaction,
            cancellationToken);
    }

    public async Task<PagedResponse<LedgerTransaction>>
        GetAccountTransactionsAsync(
            Guid accountId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken)
    {
        var query = dbContext.Transactions
            .AsNoTracking()
            .Where(x => x.AccountId == accountId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<LedgerTransaction>(
            items,
            pageNumber,
            pageSize,
            totalCount,
            (int)Math.Ceiling(totalCount / (double)pageSize));
    }

    public async Task<decimal> GetAccountBalanceAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var balance = await dbContext.Transactions
            .Where(x => x.AccountId == accountId)
            .Select(x => x.Type == TransactionType.Credit
                ? x.Amount
                : -x.Amount)
            .SumAsync(x => (decimal?)x, cancellationToken);

        return balance ?? 0m;
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}