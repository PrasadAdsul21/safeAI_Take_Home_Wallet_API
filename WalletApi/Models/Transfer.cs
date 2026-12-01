namespace WalletApi.Models;

public sealed class Transfer
{
    public string Id { get; set; } = string.Empty;
    public string FromAccountId { get; set; } = string.Empty;
    public string ToAccountId { get; set; } = string.Empty;
    public long Amount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
