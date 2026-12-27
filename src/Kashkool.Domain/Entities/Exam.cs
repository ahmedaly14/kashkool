using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

public sealed class Exam : Entity
{
    public const decimal MaxAllowedScore = 1000m;

    private Exam() { }

    private Exam(Guid workspaceId, Guid groupId, string title, DateOnly date, decimal maxScore)
    {
        WorkspaceId = workspaceId;
        GroupId = groupId;
        Title = title;
        Date = date;
        MaxScore = maxScore;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }
    public Guid GroupId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public DateOnly Date { get; private set; }
    public decimal MaxScore { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Exam Create(Guid workspaceId, Guid groupId, string title, DateOnly date, decimal maxScore)
    {
        if (workspaceId == Guid.Empty) throw new DomainException("المجموعة مطلوبة.");
        if (groupId == Guid.Empty) throw new DomainException("اختار المجموعة.");
        var clean = (title ?? string.Empty).Trim();
        if (clean.Length == 0) throw new DomainException("اسم الامتحان مطلوب.");
        if (clean.Length > 80) throw new DomainException("اسم الامتحان طويل أوي.");
        if (maxScore <= 0) throw new DomainException("الدرجة النهائية لازم تكون أكبر من صفر.");
        if (maxScore > MaxAllowedScore) throw new DomainException("الدرجة النهائية أكبر من الحد المسموح.");
        if (date.Year is < 2000 or > 2100) throw new DomainException("تاريخ الامتحان مش صحيح.");
        return new Exam(workspaceId, groupId, clean, date, decimal.Round(maxScore, 2));
    }
}
