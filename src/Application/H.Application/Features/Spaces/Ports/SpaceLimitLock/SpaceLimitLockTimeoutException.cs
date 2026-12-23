namespace Haversack.Application.Features.Spaces.Ports.SpaceLimitLock;

public sealed class SpaceLimitLockTimeoutException : Exception
{
    public SpaceLimitLockTimeoutException()
        : base("The owner's space limit lock was not obtained in time.")
    {
    }

    public SpaceLimitLockTimeoutException(string message)
        : base(message)
    {
    }

    public SpaceLimitLockTimeoutException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
