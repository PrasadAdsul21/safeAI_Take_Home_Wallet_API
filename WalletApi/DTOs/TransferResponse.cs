namespace WalletApi.DTOs;

public sealed record TransferResponse(
    string TransferId,
    string FromAccountId,
    string ToAccountId,
    long Amount,
    long FromAccountBalance,
    long ToAccountBalance,
    DateTime CreatedAtUtc);
