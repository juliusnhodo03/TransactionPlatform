using Microsoft.AspNetCore.Mvc;
using Transaction.Application.DTOs;
using Transaction.Application.Interfaces;

namespace Transaction.API.Controllers;

[ApiController]
[Route("api/transactions")]
public sealed class TransactionsController(
    ITransactionService transactionService)
    : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TransactionResponse>(
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTransactionRequest request,
        [FromHeader(Name = "Idempotency-Key")]
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Idempotency-Key header is required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var result = await transactionService.CreateAsync(
            request,
            idempotencyKey,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TransactionResponse>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await transactionService.GetByIdAsync(
            id,
            cancellationToken);

        return Ok(result);
    }
}