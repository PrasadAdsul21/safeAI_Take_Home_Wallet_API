namespace WalletApi.DTOs;

public sealed record TransferRequest(string FromAccountId, string ToAccountId, long Amount);
