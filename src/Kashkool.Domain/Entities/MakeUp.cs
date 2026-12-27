using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

/// <summary>A session a student attended outside their group to make up for an absence.</summary>
public sealed class MakeUp : Entity
{
    private MakeUp() { }

    private MakeUp(Guid workspaceId, Guid studentId, DateOnly date, string? note)
    {
        WorkspaceId = workspaceId;
        StudentId = studentId;
        Date = date;
        Note = note;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }
    public Guid StudentId { get; private set; }
    public DateOnly Date { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static MakeUp Create(Guid workspaceId, Guid studentId, DateOnly date, string? note)
    {
        if (workspaceId == Guid.Empty) throw new DomainException("المجموعة مطلوبة.");
        if (studentId == Guid.Empty) throw new DomainException("الطالب مطلوب.");
        if (date.Year is < 2000 or > 2100) throw new DomainException("التاريخ مش صحيح.");
        var cleanNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (cleanNote is { Length: > 200 }) throw new DomainException("الملاحظة طويلة أوي.");
        return new MakeUp(workspaceId, studentId, date, cleanNote);
    }
}
