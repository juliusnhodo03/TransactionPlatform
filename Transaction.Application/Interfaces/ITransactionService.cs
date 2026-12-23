using Transaction.Application.DTOs;

namespace Transaction.Application.Interfaces;

public interface ITransactionService
{
    Task<TransactionResponse> CreateAsync(
        CreateTransactionRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<TransactionResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<PagedResponse<TransactionResponse>> GetAccountTransactionsAsync(
        Guid accountId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);

    Task<decimal> GetAccountBalanceAsync(
        Guid accountId,
        CancellationToken cancellationToken);
}
