using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

public sealed class AppUser : Entity
{
    private AppUser() { }

    private AppUser(string email, string passwordHash, Guid workspaceId)
    {
        Email = email;
        PasswordHash = passwordHash;
        WorkspaceId = workspaceId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public Guid WorkspaceId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static AppUser Create(string email, string passwordHash, Guid workspaceId)
    {
        var clean = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (clean.Length == 0 || !clean.Contains('@') || clean.Length > 200)
            throw new DomainException("البريد الإلكتروني مش صحيح.");
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new DomainException("كلمة السر مطلوبة.");
        if (workspaceId == Guid.Empty) throw new DomainException("المجموعة مطلوبة.");
        return new AppUser(clean, passwordHash, workspaceId);
    }
}
