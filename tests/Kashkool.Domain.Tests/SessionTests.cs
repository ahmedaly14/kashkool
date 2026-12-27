using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using Xunit;

namespace Kashkool.Domain.Tests;

public class SessionTests
{
    [Fact]
    public void Mark_AddsAttendance_AndCountsIt()
    {
        var session = Session.Create(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 27));
        var studentId = Guid.NewGuid();

        session.Mark(studentId, true);

        Assert.Single(session.Attendance);
        Assert.Equal(1, session.PresentCount);
        Assert.Equal(0, session.AbsentCount);
    }

    [Fact]
    public void Mark_TwiceForSameStudent_UpdatesInsteadOfDuplicating()
    {
        var session = Session.Create(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 27));
        var studentId = Guid.NewGuid();

        session.Mark(studentId, true);
        session.Mark(studentId, false);

        Assert.Single(session.Attendance);
        Assert.Equal(0, session.PresentCount);
        Assert.Equal(1, session.AbsentCount);
    }

    [Fact]
    public void ReplaceAttendance_RebuildsTheList()
    {
        var session = Session.Create(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 27));
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        session.Mark(a, true);
        session.ReplaceAttendance(new[] { (a, false), (b, true) });

        Assert.Equal(2, session.Attendance.Count);
        Assert.Equal(1, session.PresentCount);
        Assert.False(session.Attendance.Single(x => x.StudentId == a).IsPresent);
    }

    [Fact]
    public void Create_RejectsMissingWorkspace()
    {
        Assert.Throws<DomainException>(() => Session.Create(Guid.Empty, Guid.NewGuid(), new DateOnly(2026, 12, 27)));
    }
}
