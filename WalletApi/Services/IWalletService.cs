using WalletApi.DTOs;

namespace WalletApi.Services;

public interface IWalletService
{
    Task<AccountResponse> CreateAccountAsync(CancellationToken cancellationToken = default);
    Task<BalanceResponse> GetBalanceAsync(string accountId, CancellationToken cancellationToken = default);
    Task<BalanceResponse> DepositAsync(string accountId, long amount, CancellationToken cancellationToken = default);
    Task<TransferResponse> TransferAsync(TransferRequest request, string? idempotencyKey = null, CancellationToken cancellationToken = default);
}
