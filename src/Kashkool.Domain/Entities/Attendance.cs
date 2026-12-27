using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

public sealed class Attendance : Entity
{
    private Attendance() { }

    internal Attendance(Guid sessionId, Guid studentId, bool isPresent)
    {
        SessionId = sessionId;
        StudentId = studentId;
        IsPresent = isPresent;
    }

    public Guid SessionId { get; private set; }
    public Guid StudentId { get; private set; }
    public bool IsPresent { get; private set; }

    internal void Set(bool isPresent) => IsPresent = isPresent;
}
