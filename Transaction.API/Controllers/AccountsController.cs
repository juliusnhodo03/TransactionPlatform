using Microsoft.AspNetCore.Mvc;
using Transaction.Application.Interfaces;

namespace Transaction.API.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(
    ITransactionService transactionService)
    : ControllerBase
{
    [HttpGet("{accountId:guid}/transactions")]
    public async Task<IActionResult> GetTransactions(
        Guid accountId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result =
            await transactionService.GetAccountTransactionsAsync(
                accountId,
                pageNumber,
                pageSize,
                cancellationToken);

        return Ok(result);
    }

    [HttpGet("{accountId:guid}/balance")]
    public async Task<IActionResult> GetBalance(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var balance =
            await transactionService.GetAccountBalanceAsync(
                accountId,
                cancellationToken);

        return Ok(new
        {
            AccountId = accountId,
            Balance = balance
        });
    }
}