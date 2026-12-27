using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

/// <summary>One class meeting. Attendance is the only thing it owns.</summary>
public sealed class Session : Entity
{
    private readonly List<Attendance> _attendance = new();

    private Session() { }

    private Session(Guid workspaceId, Guid groupId, DateOnly date)
    {
        WorkspaceId = workspaceId;
        GroupId = groupId;
        Date = date;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }
    public Guid GroupId { get; private set; }
    public DateOnly Date { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<Attendance> Attendance => _attendance;

    public int PresentCount => _attendance.Count(a => a.IsPresent);
    public int AbsentCount => _attendance.Count(a => !a.IsPresent);

    public static Session Create(Guid workspaceId, Guid groupId, DateOnly date)
    {
        if (workspaceId == Guid.Empty) throw new DomainException("المجموعة مطلوبة.");
        if (groupId == Guid.Empty) throw new DomainException("اختار المجموعة.");
        if (date.Year < 2000 || date.Year > 2100) throw new DomainException("التاريخ مش صحيح.");
        return new Session(workspaceId, groupId, date);
    }

    /// <summary>Sets attendance for a student. Calling it twice updates the same record.</summary>
    public void Mark(Guid studentId, bool isPresent)
    {
        if (studentId == Guid.Empty) throw new DomainException("الطالب مطلوب.");
        var existing = _attendance.FirstOrDefault(a => a.StudentId == studentId);
        if (existing is not null) { existing.Set(isPresent); return; }
        _attendance.Add(new Attendance(Id, studentId, isPresent));
    }

    /// <summary>
    /// Rewrites attendance for the whole group. Existing rows are kept and flipped rather than
    /// deleted, so saving the same day twice never leaves orphan rows behind.
    /// </summary>
    public void ReplaceAttendance(IEnumerable<(Guid StudentId, bool IsPresent)> entries)
    {
        foreach (var record in _attendance) record.Set(false);
        foreach (var (studentId, isPresent) in entries) Mark(studentId, isPresent);
    }
}
