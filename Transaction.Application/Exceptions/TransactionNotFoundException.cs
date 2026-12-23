using System;
using System.Collections.Generic;
using System.Text;

namespace Transaction.Application.Exceptions;

public sealed class TransactionNotFoundException(Guid transactionId)
    : Exception($"Transaction '{transactionId}' was not found.")
{
    public Guid TransactionId { get; } = transactionId;
}
