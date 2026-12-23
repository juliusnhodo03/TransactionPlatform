using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Transaction.Application.DTOs;
using Transaction.Application.Exceptions;
using Transaction.Application.Interfaces;
using Transaction.Domain.Entities;

namespace Transaction.Application.Services;

public sealed class TransactionService(
    ITransactionRepository transactionRepository,
    ILogger<TransactionService> logger)
    : ITransactionService
{
    private const int MaximumPageSize = 100;
    private const int MaximumIdempotencyKeyLength = 128;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<TransactionResponse> CreateAsync(
        CreateTransactionRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateCreateRequest(request);
        ValidateIdempotencyKey(idempotencyKey);

        cancellationToken.ThrowIfCancellationRequested();

        if (!await transactionRepository.AccountExistsAsync(
                request.AccountId,
                cancellationToken))
        {
            throw new AccountNotFoundException(request.AccountId);
        }

        var requestHash = CalculateRequestHash(request);

        // First check: handle ordinary client retries without inserting again.
        var existingTransaction =
            await transactionRepository.GetByIdempotencyKeyAsync(
                request.AccountId,
                idempotencyKey,
                cancellationToken);

        if (existingTransaction is not null)
        {
            return ReturnExistingOrThrow(
                existingTransaction,
                requestHash,
                request.AccountId);
        }

        var transaction = new LedgerTransaction
        {
            Id = Guid.NewGuid(),
            AccountId = request.AccountId,
            Amount = request.Amount,
            Type = request.Type,
            Description = request.Description.Trim(),
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            CreatedAt = DateTimeOffset.UtcNow
        };

        try
        {
            await transactionRepository.AddAsync(
                transaction,
                cancellationToken);

            await transactionRepository.SaveChangesAsync(
                cancellationToken);

            logger.LogInformation(
                "Transaction {TransactionId} created for account {AccountId}.",
                transaction.Id,
                transaction.AccountId);

            return MapToResponse(transaction);
        }
        catch (DuplicateIdempotencyKeyException)
        {
            // Another request may have inserted the same key after our
            // initial lookup. Retrieve the winning transaction.
            var concurrentTransaction =
                await transactionRepository.GetByIdempotencyKeyAsync(
                    request.AccountId,
                    idempotencyKey,
                    cancellationToken);

            if (concurrentTransaction is null)
            {
                // The repository reported a duplicate, but the record
                // cannot be retrieved. Preserve the original failure.
                throw;
            }

            logger.LogInformation(
                "Idempotent transaction request replayed for account {AccountId}.",
                request.AccountId);

            return ReturnExistingOrThrow(
                concurrentTransaction,
                requestHash,
                request.AccountId);
        }
    }

    public async Task<decimal> GetAccountBalanceAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException(
                "Account ID cannot be empty.",
                nameof(accountId));
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (!await transactionRepository.AccountExistsAsync(
                accountId,
                cancellationToken))
        {
            throw new AccountNotFoundException(accountId);
        }

        var balance = await transactionRepository.GetAccountBalanceAsync(
            accountId,
            cancellationToken);

        logger.LogDebug(
            "Retrieved balance for account {AccountId}.",
            accountId);

        return balance;
    }

    public async Task<PagedResponse<TransactionResponse>>
        GetAccountTransactionsAsync(
            Guid accountId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken)
    {
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException(
                "Account ID cannot be empty.",
                nameof(accountId));
        }

        ValidatePagination(pageNumber, pageSize);

        cancellationToken.ThrowIfCancellationRequested();

        if (!await transactionRepository.AccountExistsAsync(
                accountId,
                cancellationToken))
        {
            throw new AccountNotFoundException(accountId);
        }

        var result =
            await transactionRepository.GetAccountTransactionsAsync(
                accountId,
                pageNumber,
                pageSize,
                cancellationToken);

        var responses = result.Items
            .Select(MapToResponse)
            .ToList();

        logger.LogDebug(
            "Retrieved {TransactionCount} transactions for account {AccountId}. " +
            "Page: {PageNumber}, PageSize: {PageSize}.",
            responses.Count,
            accountId,
            pageNumber,
            pageSize);

        return new PagedResponse<TransactionResponse>(      
            responses,
            pageNumber,
            pageSize,
            result.TotalCount,
            result.TotalPages
        );
    }

    public async Task<TransactionResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Transaction ID cannot be empty.",
                nameof(id));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var transaction = await transactionRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (transaction is null)
        {
            throw new TransactionNotFoundException(id);
        }

        logger.LogDebug(
            "Retrieved transaction {TransactionId}.",
            id);

        return MapToResponse(transaction);
    }

    private static void ValidateCreateRequest(
        CreateTransactionRequest request)
    {
        if (request.AccountId == Guid.Empty)
        {
            throw new ArgumentException(
                "Account ID is required.",
                nameof(request.AccountId));
        }

        if (request.Amount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.Amount),
                "Transaction amount must be greater than zero.");
        }

        if (!Enum.IsDefined(typeof(TransactionType), request.Type))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.Type),
                "Transaction type is invalid.");
        }

        if (request.Description?.Length > 500)
        {
            throw new ArgumentException(
                "Description cannot exceed 500 characters.",
                nameof(request.Description));
        }
    }

    private static void ValidateIdempotencyKey(string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new ArgumentException(
                "An idempotency key is required.",
                nameof(idempotencyKey));
        }

        if (idempotencyKey.Length > MaximumIdempotencyKeyLength)
        {
            throw new ArgumentException(
                $"Idempotency key cannot exceed " +
                $"{MaximumIdempotencyKeyLength} characters.",
                nameof(idempotencyKey));
        }
    }

    private static void ValidatePagination(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Page number must be greater than zero.");
        }

        if (pageSize < 1 || pageSize > MaximumPageSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                $"Page size must be between 1 and {MaximumPageSize}.");
        }
    }

    private static string CalculateRequestHash(
        CreateTransactionRequest request)
    {
        // Hash only the fields that determine the transaction's meaning.
        // Normalize text so inconsequential whitespace does not change
        // the idempotency comparison.
        var canonicalRequest = new
        {
            request.AccountId,
            Amount = request.Amount,
            Type = (int)request.Type,
            Description = request.Description?.Trim()
        };

        var payload = JsonSerializer.Serialize(
            canonicalRequest,
            JsonOptions);

        var hash = SHA256.HashData(
            Encoding.UTF8.GetBytes(payload));

        return Convert.ToHexString(hash);
    }

    private static TransactionResponse ReturnExistingOrThrow(
        LedgerTransaction existingTransaction,
        string requestHash,
        Guid accountId)
    {
        if (!string.Equals(
                existingTransaction.RequestHash,
                requestHash,
                StringComparison.Ordinal))
        {
            throw new IdempotencyConflictException(
                $"The idempotency key has already been used for a " +
                $"different transaction on account '{accountId}'.");
        }

        return MapToResponse(existingTransaction);
    }

    private static TransactionResponse MapToResponse(
        LedgerTransaction transaction)
    {
        return new TransactionResponse(
            transaction.Id,
            transaction.AccountId,
            transaction.Type,
            transaction.Amount,
            transaction.Description,
            transaction.CreatedAt
        );
    }
}