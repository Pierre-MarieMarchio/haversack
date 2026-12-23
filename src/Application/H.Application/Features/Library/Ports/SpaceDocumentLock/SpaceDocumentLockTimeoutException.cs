namespace Haversack.Application.Features.Library.Ports.SpaceDocumentLock;

public sealed class SpaceDocumentLockTimeoutException : Exception
{
    public SpaceDocumentLockTimeoutException()
        : base("The space's document limit lock was not obtained in time.")
    {
    }

    public SpaceDocumentLockTimeoutException(string message)
        : base(message)
    {
    }

    public SpaceDocumentLockTimeoutException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
