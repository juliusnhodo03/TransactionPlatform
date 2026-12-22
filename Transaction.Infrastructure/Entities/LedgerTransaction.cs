namespace Transaction.Infrastructure.Entities;

public enum TransactionType
{
    Credit = 1,
    Debit = 2
}

public sealed class LedgerTransaction
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public TransactionType Type { get; set; }

    public decimal Amount { get; set; }

    public string Description { get; set; } = string.Empty;

    public string IdempotencyKey { get; set; } = string.Empty;

    public string RequestHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Account Account { get; set; } = null!;
}
