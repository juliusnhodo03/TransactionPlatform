namespace Transaction.Infrastructure.Entities;

public sealed class Account
{
    public Guid Id { get; set; }

    public string AccountNumber { get; set; } = string.Empty;

    public string Currency { get; set; } = "ZAR";

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<LedgerTransaction> Transactions { get; set; }
        = new List<LedgerTransaction>();
}
