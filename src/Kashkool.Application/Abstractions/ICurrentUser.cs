namespace Kashkool.Application.Abstractions;

/// <summary>The authenticated caller, resolved from the JWT by the API layer.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? WorkspaceId { get; }
}
