namespace WalletApi.DTOs;

public sealed record ErrorResponse(string Error, string Message, string? TraceId = null);
