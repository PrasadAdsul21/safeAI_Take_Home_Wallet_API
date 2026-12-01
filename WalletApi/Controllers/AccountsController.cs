using Microsoft.AspNetCore.Mvc;
using WalletApi.DTOs;
using WalletApi.Services;

namespace WalletApi.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController : ControllerBase
{
    private readonly IWalletService _walletService;

    public AccountsController(IWalletService walletService)
    {
        _walletService = walletService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AccountResponse>> CreateAccount(CancellationToken cancellationToken)
    {
        var account = await _walletService.CreateAccountAsync(cancellationToken);
        return CreatedAtAction(nameof(GetBalance), new { accountId = account.AccountId }, account);
    }

    [HttpPost("{accountId}/deposit")]
    [ProducesResponseType(typeof(BalanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BalanceResponse>> Deposit(
        string accountId,
        [FromBody] DepositRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _walletService.DepositAsync(accountId, request.Amount, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{accountId}/balance")]
    [ProducesResponseType(typeof(BalanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BalanceResponse>> GetBalance(
        string accountId,
        CancellationToken cancellationToken)
    {
        var result = await _walletService.GetBalanceAsync(accountId, cancellationToken);
        return Ok(result);
    }
}
