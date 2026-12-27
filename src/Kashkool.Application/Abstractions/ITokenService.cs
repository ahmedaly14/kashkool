using Kashkool.Domain.Entities;

namespace Kashkool.Application.Abstractions;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(AppUser user, Workspace workspace);
    string CreateRefreshTokenValue();
}
