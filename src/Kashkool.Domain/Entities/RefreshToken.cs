using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

public sealed class RefreshToken : Entity
{
    private RefreshToken() { }

    private RefreshToken(Guid userId, string token, DateTimeOffset expiresAt)
    {
        UserId = userId;
        Token = token;
        ExpiresAt = expiresAt;
    }

    public Guid UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTimeOffset.UtcNow;

    public static RefreshToken Issue(Guid userId, string token, DateTimeOffset expiresAt)
    {
        if (userId == Guid.Empty) throw new DomainException("المستخدم مطلوب.");
        if (string.IsNullOrWhiteSpace(token)) throw new DomainException("التوكن مطلوب.");
        return new RefreshToken(userId, token, expiresAt);
    }

    public void Revoke()
    {
        if (RevokedAt is not null) return;
        RevokedAt = DateTimeOffset.UtcNow;
    }
}
