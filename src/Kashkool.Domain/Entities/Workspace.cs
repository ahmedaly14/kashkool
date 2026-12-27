using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

/// <summary>A tutoring workspace. Owns every student, session and payment.</summary>
public sealed class Workspace : Entity
{
    private Workspace() { }

    private Workspace(string name, bool isDemo)
    {
        Name = name;
        IsDemo = isDemo;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public string Name { get; private set; } = string.Empty;
    public bool IsDemo { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Workspace Create(string name, bool isDemo = false)
    {
        var clean = (name ?? string.Empty).Trim();
        if (clean.Length == 0) throw new DomainException("اسم المجموعة مطلوب.");
        if (clean.Length > 80) throw new DomainException("اسم المجموعة طويل أوي.");
        return new Workspace(clean, isDemo);
    }
}
