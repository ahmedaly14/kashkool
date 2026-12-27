using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Kashkool.Application.Abstractions;
using Kashkool.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Kashkool.Infrastructure.Security;

public sealed class JwtTokenService : ITokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IConfiguration configuration) => _options = JwtOptions.FromConfiguration(configuration);

    public AccessToken CreateAccessToken(AppUser user, Workspace workspace)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(_options.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim("workspaceId", workspace.Id.ToString()),
            new Claim("workspaceName", workspace.Name)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public string CreateRefreshTokenValue() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
}

public sealed record JwtOptions(string Key, string Issuer, string Audience, int AccessTokenMinutes)
{
    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            key = "kashkool-development-signing-key-change-me-32chars";
        return new JwtOptions(
            key,
            configuration["Jwt:Issuer"] ?? "kashkool",
            configuration["Jwt:Audience"] ?? "kashkool-client",
            int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var minutes) ? minutes : 60);
    }
}
