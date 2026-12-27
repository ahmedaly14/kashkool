using System.Security.Claims;
using Kashkool.Application.Abstractions;

namespace Kashkool.Api.Infrastructure;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    public Guid? UserId => Read(ClaimTypes.NameIdentifier);

    public Guid? WorkspaceId => Read("workspaceId");

    private Guid? Read(string claimType)
    {
        var raw = _accessor.HttpContext?.User.FindFirstValue(claimType);
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
