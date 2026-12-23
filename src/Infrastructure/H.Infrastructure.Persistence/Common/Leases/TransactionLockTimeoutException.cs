namespace Haversack.Infrastructure.Persistence.Common.Leases;

public sealed class TransactionLockTimeoutException : Exception
{
    public TransactionLockTimeoutException()
    {
    }

    public TransactionLockTimeoutException(string message)
        : base(message)
    {
    }

    public TransactionLockTimeoutException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
