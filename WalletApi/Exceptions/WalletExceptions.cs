namespace WalletApi.Exceptions;

public abstract class WalletException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    protected WalletException(string message, int statusCode, string errorCode)
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}

public sealed class NotFoundException : WalletException
{
    public NotFoundException(string message)
        : base(message, StatusCodes.Status404NotFound, "not_found")
    {
    }
}

public sealed class ValidationException : WalletException
{
    public ValidationException(string message)
        : base(message, StatusCodes.Status400BadRequest, "validation_error")
    {
    }
}

public sealed class InsufficientBalanceException : WalletException
{
    public InsufficientBalanceException(string message)
        : base(message, StatusCodes.Status422UnprocessableEntity, "insufficient_balance")
    {
    }
}

public sealed class ConflictException : WalletException
{
    public ConflictException(string message)
        : base(message, StatusCodes.Status409Conflict, "conflict")
    {
    }
}
