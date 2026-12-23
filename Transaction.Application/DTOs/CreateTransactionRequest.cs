using System.ComponentModel.DataAnnotations;
using Transaction.Domain.Entities;

namespace Transaction.Application.DTOs;

public sealed class CreateTransactionRequest
{
    [Required]
    public Guid AccountId { get; init; }

    [Required]
    [EnumDataType(typeof(TransactionType))]
    public TransactionType Type { get; init; }

    [Range(
        typeof(decimal),
        "0.01",
        "999999999999999",
        ErrorMessage = "Amount must be greater than zero.")]
    public decimal Amount { get; init; }

    [Required]
    [StringLength(250, MinimumLength = 3)]
    public string Description { get; init; } = string.Empty;
}