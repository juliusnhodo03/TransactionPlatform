using Transaction.Domain.Entities;

namespace Transaction.Application.DTOs;

public sealed record TransactionResponse(
    Guid Id,
    Guid AccountId,
    TransactionType Type,
    decimal Amount,
    string Description,
    DateTimeOffset CreatedAt);