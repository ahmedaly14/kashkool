using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

/// <summary>A read-only, unguessable share link that a parent can open without an account.</summary>
public sealed class ParentLink : Entity
{
    public const int MinTokenLength = 20;

    private ParentLink() { }

    private ParentLink(Guid studentId, string token)
    {
        StudentId = studentId;
        Token = token;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid StudentId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsActive => RevokedAt is null;

    public static ParentLink Create(Guid studentId, string token)
    {
        if (studentId == Guid.Empty) throw new DomainException("الطالب مطلوب.");
        var clean = (token ?? string.Empty).Trim();
        if (clean.Length < MinTokenLength) throw new DomainException("الرابط قصير أوي.");
        return new ParentLink(studentId, clean);
    }

    public void Revoke()
    {
        if (RevokedAt is not null) return;
        RevokedAt = DateTimeOffset.UtcNow;
    }
}
