using Transaction.Application.DTOs;
using Transaction.Domain.Entities;

namespace Transaction.Application.Interfaces;

public interface ITransactionRepository
{
    Task<LedgerTransaction?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<LedgerTransaction?> GetByIdempotencyKeyAsync(
        Guid accountId,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<bool> AccountExistsAsync(
        Guid accountId,
        CancellationToken cancellationToken);

    Task AddAsync(
        LedgerTransaction transaction,
        CancellationToken cancellationToken);

    Task<PagedResponse<LedgerTransaction>> GetAccountTransactionsAsync(
        Guid accountId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);

    Task<decimal> GetAccountBalanceAsync(
        Guid accountId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(
        CancellationToken cancellationToken);
}