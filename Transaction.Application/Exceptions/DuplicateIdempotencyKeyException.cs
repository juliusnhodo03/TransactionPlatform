
namespace Transaction.Application.Exceptions;

public sealed class DuplicateIdempotencyKeyException(
    Guid accountId,
    string idempotencyKey)
    : Exception(
        $"A transaction already exists for account '{accountId}' " +
        $"with the supplied idempotency key.")
{
    public Guid AccountId { get; } = accountId;
    public string IdempotencyKey { get; } = idempotencyKey;
}
