namespace WalletApi.Models;

public sealed class Account
{
    public string Id { get; set; } = string.Empty;
    public long Balance { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
