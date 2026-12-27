namespace Kashkool.Domain.Common;

/// <summary>Thrown when a domain invariant is violated. Messages are user-facing Arabic.</summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
