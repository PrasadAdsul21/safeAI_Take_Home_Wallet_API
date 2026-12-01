# Wallet API

A lightweight, reliable backend Wallet API built with ASP.NET Core, Entity Framework Core, and SQLite. It supports creating wallet accounts, depositing funds, reading balances, and executing atomic money transfers in integer paise.

## 1. Project Overview

The Wallet API provides core ledger operations with strict financial invariants:

- All monetary values are stored and calculated as 64-bit integer **paise** (`long`), avoiding floating-point precision issues.
- Account balances can never become negative (enforced in both the service layer and a SQLite `CHECK (Balance >= 0)` constraint).
- Money transfers execute inside database transactions so debits and credits succeed or fail atomically.
- Optional `Idempotency-Key` support prevents duplicate transfer execution on retries and rejects key reuse with mismatched payloads.

## 2. Technology Stack

- **Language:** C#
- **Framework:** ASP.NET Core Web API (.NET 9.0)
- **ORM:** Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite`)
- **Database:** SQLite (WAL mode)
- **API Documentation:** Swagger / OpenAPI (`Swashbuckle.AspNetCore`)
- **Testing:** xUnit + `Microsoft.AspNetCore.Mvc.Testing`

## 3. Prerequisites

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) or later

## 4. Quick Start (One-Command Startup)

From the repository root, run:

```bash
dotnet run --project WalletApi
```

The API will start on `http://localhost:5050` with Swagger UI available at:

```text
http://localhost:5050/swagger
```

## 5. API Endpoints

| Method | Endpoint | Description | Success Status |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/accounts` | Create a new wallet account with `0` balance | `201 Created` |
| `POST` | `/api/accounts/{accountId}/deposit` | Deposit positive integer paise into an account | `200 OK` |
| `GET` | `/api/accounts/{accountId}/balance` | Retrieve the current balance of an account | `200 OK` |
| `POST` | `/api/transfers` | Transfer paise atomically between two accounts (supports `Idempotency-Key` header) | `200 OK` |

### Error Status Codes

- `400 Bad Request` — Invalid input (zero/negative amount, same sender and receiver, missing fields, overflow).
- `404 Not Found` — Account does not exist.
- `409 Conflict` — `Idempotency-Key` reused with a different transfer payload.
- `422 Unprocessable Entity` — Insufficient balance for transfer.
- `500 Internal Server Error` — Unexpected server error (internal details are never exposed).

## 6. Example Requests and Responses

### Create Account

```bash
curl -X POST http://localhost:5050/api/accounts
```

Response (`201 Created`):

```json
{
  "accountId": "3f2a1b4c5d6e7f8091a2b3c4d5e6f708",
  "balance": 0,
  "createdAtUtc": "2026-12-01T14:15:00Z"
}
```

### Deposit Money

```bash
curl -X POST http://localhost:5050/api/accounts/3f2a1b4c5d6e7f8091a2b3c4d5e6f708/deposit \
  -H "Content-Type: application/json" \
  -d '{"amount": 10000}'
```

Response (`200 OK`):

```json
{
  "accountId": "3f2a1b4c5d6e7f8091a2b3c4d5e6f708",
  "balance": 10000
}
```

### Read Balance

```bash
curl http://localhost:5050/api/accounts/3f2a1b4c5d6e7f8091a2b3c4d5e6f708/balance
```

Response (`200 OK`):

```json
{
  "accountId": "3f2a1b4c5d6e7f8091a2b3c4d5e6f708",
  "balance": 10000
}
```

### Transfer Money

```bash
curl -X POST http://localhost:5050/api/transfers \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: order-12345" \
  -d '{
    "fromAccountId": "3f2a1b4c5d6e7f8091a2b3c4d5e6f708",
    "toAccountId": "9a8b7c6d5e4f3a2b1c0d9e8f7a6b5c4d",
    "amount": 4000
  }'
```

Response (`200 OK`):

```json
{
  "transferId": "7c6d5e4f3a2b1c0d9e8f7a6b5c4d3e2f",
  "fromAccountId": "3f2a1b4c5d6e7f8091a2b3c4d5e6f708",
  "toAccountId": "9a8b7c6d5e4f3a2b1c0d9e8f7a6b5c4d",
  "amount": 4000,
  "fromAccountBalance": 6000,
  "toAccountBalance": 4000,
  "createdAtUtc": "2026-12-01T14:16:00Z"
}
```

### Error Response Example (Insufficient Balance)

Response (`422 Unprocessable Entity`):

```json
{
  "error": "insufficient_balance",
  "message": "Insufficient balance in account '3f2a1b4c5d6e7f8091a2b3c4d5e6f708'. Available: 2000 paise, requested: 3000 paise.",
  "traceId": "0HN1234567890:00000001"
}
```

## 7. Running Automated Tests

Run the full xUnit test suite from the repository root:

```bash
dotnet test
```

The suite covers:

- Successful transfers and total money conservation (unit + HTTP integration)
- Insufficient balance rejection without partial updates (unit + HTTP integration)
- Invalid deposit/transfer amounts, overflow protection, same-account transfers, and nonexistent accounts
- `Idempotency-Key` replay and payload mismatch rejection
- Concurrent transfers under parallel execution

## 8. Database and Persistence

- The application uses SQLite configured via `ConnectionStrings:WalletDatabase` in `WalletApi/appsettings.json` (default: `Data Source=wallet.db`).
- On startup, `WalletDbContext.Database.EnsureCreated()` initializes the schema (`Accounts`, `Transfers`, `IdempotencyRecords`) and enables WAL mode (`PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;`).
- Account balances, transfer history, and idempotency records persist across application restarts in `wallet.db`.

## 9. Known Limitations

- **Single-process write serialization:** Concurrent writes are serialized in-process using `WalletWriteLock` (`SemaphoreSlim`) alongside SQLite transactions. This is well-suited for a single-instance SQLite deployment, but would not coordinate writes across multiple horizontal instances.
- **Schema evolution:** Uses `EnsureCreated()` for zero-friction setup rather than EF Core Migrations; schema changes to an existing database file require recreating the DB or adopting migrations.
- **No authentication/authorization:** Out of scope for this assignment.

## 10. Future Improvement

Adopt **double-entry ledger accounting** (recording immutable debit/credit journal entries per transaction rather than mutating a single balance column in place) paired with **PostgreSQL** and row-level locking (`SELECT ... FOR UPDATE`) for multi-instance horizontal scalability and full auditability.
