using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WalletApi.Data;
using WalletApi.DTOs;
using WalletApi.Exceptions;
using WalletApi.Models;

namespace WalletApi.Services;

public sealed class WalletService : IWalletService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly WalletDbContext _dbContext;
    private readonly WalletWriteLock _writeLock;

    public WalletService(WalletDbContext dbContext, WalletWriteLock writeLock)
    {
        _dbContext = dbContext;
        _writeLock = writeLock;
    }

    public async Task<AccountResponse> CreateAccountAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var account = new Account
        {
            Id = Guid.NewGuid().ToString("N"),
            Balance = 0,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        using var _ = await _writeLock.AcquireAsync(cancellationToken);
        _dbContext.Accounts.Add(account);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AccountResponse(account.Id, account.Balance, account.CreatedAtUtc);
    }

    public async Task<BalanceResponse> GetBalanceAsync(string accountId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accountId))
        {
            throw new ValidationException("Account ID is required.");
        }

        var account = await _dbContext.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken);

        if (account is null)
        {
            throw new NotFoundException($"Account '{accountId}' was not found.");
        }

        return new BalanceResponse(account.Id, account.Balance);
    }

    public async Task<BalanceResponse> DepositAsync(string accountId, long amount, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(accountId))
        {
            throw new ValidationException("Account ID is required.");
        }

        if (amount <= 0)
        {
            throw new ValidationException("Deposit amount must be greater than zero.");
        }

        using var _ = await _writeLock.AcquireAsync(cancellationToken);
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var account = await _dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken);

        if (account is null)
        {
            throw new NotFoundException($"Account '{accountId}' was not found.");
        }

        if (long.MaxValue - account.Balance < amount)
        {
            throw new ValidationException("Deposit amount would cause account balance overflow.");
        }

        account.Balance += amount;
        account.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new BalanceResponse(account.Id, account.Balance);
    }

    public async Task<TransferResponse> TransferAsync(
        TransferRequest request,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        ValidateTransferRequest(request);

        var normalizedKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (normalizedKey is not null && normalizedKey.Length > 128)
        {
            throw new ValidationException("Idempotency-Key must not exceed 128 characters.");
        }

        var requestHash = normalizedKey is not null ? ComputeRequestHash(request) : null;

        using var _ = await _writeLock.AcquireAsync(cancellationToken);
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (normalizedKey is not null)
        {
            var existingRecord = await _dbContext.IdempotencyRecords
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.IdempotencyKey == normalizedKey, cancellationToken);

            if (existingRecord is not null)
            {
                if (!string.Equals(existingRecord.RequestHash, requestHash, StringComparison.Ordinal))
                {
                    throw new ConflictException("Idempotency-Key cannot be reused with a different transfer payload.");
                }

                var cachedResponse = JsonSerializer.Deserialize<TransferResponse>(existingRecord.ResponseBody, JsonOptions);
                if (cachedResponse is not null)
                {
                    return cachedResponse;
                }
            }
        }

        var fromAccount = await _dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Id == request.FromAccountId, cancellationToken);

        if (fromAccount is null)
        {
            throw new NotFoundException($"Sender account '{request.FromAccountId}' was not found.");
        }

        var toAccount = await _dbContext.Accounts
            .FirstOrDefaultAsync(a => a.Id == request.ToAccountId, cancellationToken);

        if (toAccount is null)
        {
            throw new NotFoundException($"Receiver account '{request.ToAccountId}' was not found.");
        }

        if (fromAccount.Balance < request.Amount)
        {
            throw new InsufficientBalanceException(
                $"Insufficient balance in account '{request.FromAccountId}'. Available: {fromAccount.Balance} paise, requested: {request.Amount} paise.");
        }

        if (long.MaxValue - toAccount.Balance < request.Amount)
        {
            throw new ValidationException("Transfer amount would cause receiver balance overflow.");
        }

        var now = DateTime.UtcNow;
        fromAccount.Balance -= request.Amount;
        fromAccount.UpdatedAtUtc = now;

        toAccount.Balance += request.Amount;
        toAccount.UpdatedAtUtc = now;

        var transfer = new Transfer
        {
            Id = Guid.NewGuid().ToString("N"),
            FromAccountId = request.FromAccountId,
            ToAccountId = request.ToAccountId,
            Amount = request.Amount,
            CreatedAtUtc = now
        };

        _dbContext.Transfers.Add(transfer);

        var response = new TransferResponse(
            transfer.Id,
            transfer.FromAccountId,
            transfer.ToAccountId,
            transfer.Amount,
            fromAccount.Balance,
            toAccount.Balance,
            transfer.CreatedAtUtc);

        if (normalizedKey is not null && requestHash is not null)
        {
            _dbContext.IdempotencyRecords.Add(new IdempotencyRecord
            {
                IdempotencyKey = normalizedKey,
                RequestHash = requestHash,
                StatusCode = StatusCodes.Status200OK,
                ResponseBody = JsonSerializer.Serialize(response, JsonOptions),
                CreatedAtUtc = now
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    private static void ValidateTransferRequest(TransferRequest request)
    {
        if (request is null)
        {
            throw new ValidationException("Transfer request body is required.");
        }

        if (string.IsNullOrWhiteSpace(request.FromAccountId))
        {
            throw new ValidationException("Sender account ID (fromAccountId) is required.");
        }

        if (string.IsNullOrWhiteSpace(request.ToAccountId))
        {
            throw new ValidationException("Receiver account ID (toAccountId) is required.");
        }

        if (string.Equals(request.FromAccountId, request.ToAccountId, StringComparison.Ordinal))
        {
            throw new ValidationException("Sender and receiver accounts must be different.");
        }

        if (request.Amount <= 0)
        {
            throw new ValidationException("Transfer amount must be greater than zero.");
        }
    }

    private static string ComputeRequestHash(TransferRequest request)
    {
        var payload = $"{request.FromAccountId}\n{request.ToAccountId}\n{request.Amount}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }
}
