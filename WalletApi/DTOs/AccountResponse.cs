namespace WalletApi.DTOs;

public sealed record AccountResponse(string AccountId, long Balance, DateTime CreatedAtUtc);
