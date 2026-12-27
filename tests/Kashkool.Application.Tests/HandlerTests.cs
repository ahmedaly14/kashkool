using Kashkool.Application.Common;
using Kashkool.Application.Payments;
using Kashkool.Application.Sessions;
using Kashkool.Application.Students;
using Kashkool.Domain.Common;
using Xunit;

namespace Kashkool.Application.Tests;

public class StudentHandlerTests
{
    [Fact]
    public async Task AddStudent_SavesInsideCallerWorkspace()
    {
        using var h = new Harness();
        var workspaceId = h.SeedWorkspace();
        var handler = new AddStudentHandler(h.Db, h.User);

        var dto = await handler.Handle(new AddStudentCommand("سلمى حسن", "01001234567", 300m, null), default);

        Assert.Equal("سلمى حسن", dto.Name);
        Assert.Equal(300m, dto.MonthlyFee);
        Assert.Equal(workspaceId, Assert.Single(h.Db.Students).WorkspaceId);
    }

    [Fact]
    public async Task GetStudents_OnlyReturnsActiveStudentsOfCallerWorkspace()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        h.SeedStudent("يوسف", 400m);
        var removed = h.SeedStudent("مريم", 350m);
        removed.Deactivate();
        h.Db.SaveChanges();

        var handler = new GetStudentsHandler(h.Db, h.User);
        var students = await handler.Handle(new GetStudentsQuery(), default);

        Assert.Equal("يوسف", Assert.Single(students).Name);
    }

    [Fact]
    public async Task AddStudent_RejectsEmptyName()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        var handler = new AddStudentHandler(h.Db, h.User);
        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new AddStudentCommand("  ", null, 100m, null), default));
    }
}

public class SessionHandlerTests
{
    [Fact]
    public async Task SaveSession_StoresAttendance_AndReadingItBackMatches()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        var group = h.SeedGroup();
        var a = h.SeedStudent("يوسف", 400m, null, group.Id);
        var b = h.SeedStudent("مريم", 350m, null, group.Id);
        var date = new DateOnly(2026, 12, 27);

        var save = new SaveSessionHandler(h.Db, h.User);
        var saved = await save.Handle(new SaveSessionCommand(group.Id, date, new[] { a.Id }), default);

        Assert.Equal(2, saved.TotalCount);
        Assert.Equal(1, saved.PresentCount);

        var read = new GetSessionHandler(h.Db, h.User);
        var loaded = await read.Handle(new GetSessionQuery(group.Id, date), default);

        Assert.True(loaded.Students.Single(s => s.Id == a.Id).IsPresent);
        Assert.False(loaded.Students.Single(s => s.Id == b.Id).IsPresent);
    }

    [Fact]
    public async Task SaveSession_TwiceOnSameDay_UpdatesInsteadOfDuplicating()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        var group = h.SeedGroup();
        var a = h.SeedStudent("يوسف", 400m, null, group.Id);
        var date = new DateOnly(2026, 12, 27);
        var save = new SaveSessionHandler(h.Db, h.User);

        await save.Handle(new SaveSessionCommand(group.Id, date, new[] { a.Id }), default);
        var second = await save.Handle(new SaveSessionCommand(group.Id, date, Array.Empty<Guid>()), default);

        Assert.Equal(0, second.PresentCount);
        Assert.Single(h.Db.Sessions);
    }

    [Fact]
    public async Task SaveSession_RejectsStudentFromAnotherWorkspace()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        var group = h.SeedGroup();
        var outsider = Kashkool.Domain.Entities.Student.Create(Guid.NewGuid(), "غريب", null, 100m);
        h.Db.Students.Add(outsider);
        h.Db.SaveChanges();

        var save = new SaveSessionHandler(h.Db, h.User);
        await Assert.ThrowsAsync<DomainException>(() =>
            save.Handle(new SaveSessionCommand(group.Id, new DateOnly(2026, 12, 27), new[] { outsider.Id }), default));
    }
}

public class PaymentHandlerTests
{
    [Fact]
    public async Task SetPayment_MarksPaidWithTheStudentFee()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        var student = h.SeedStudent("عمر", 450m);
        var handler = new SetPaymentHandler(h.Db, h.User);

        var month = await handler.Handle(new SetPaymentCommand(student.Id, 2026, 12, true), default);

        var row = Assert.Single(month.Rows);
        Assert.True(row.Paid);
        Assert.Equal(450m, row.PaidAmount);
        Assert.Equal(450m, month.TotalCollected);
        Assert.Equal(0m, month.TotalOutstanding);
    }

    [Fact]
    public async Task SetPayment_False_RemovesThePayment()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        var student = h.SeedStudent("عمر", 450m);
        var handler = new SetPaymentHandler(h.Db, h.User);

        await handler.Handle(new SetPaymentCommand(student.Id, 2026, 12, true), default);
        var month = await handler.Handle(new SetPaymentCommand(student.Id, 2026, 12, false), default);

        Assert.False(Assert.Single(month.Rows).Paid);
        Assert.Equal(0m, month.TotalCollected);
        Assert.Empty(h.Db.Payments);
    }

    [Fact]
    public async Task GetMonth_SeparatesPaidFromOwing()
    {
        using var h = new Harness();
        h.SeedWorkspace();
        var paid = h.SeedStudent("يوسف", 400m);
        h.SeedStudent("مريم", 350m);
        await new SetPaymentHandler(h.Db, h.User).Handle(new SetPaymentCommand(paid.Id, 2026, 12, true), default);

        var month = await new GetMonthHandler(h.Db, h.User).Handle(new GetMonthQuery(2026, 12), default);

        Assert.Equal(750m, month.TotalExpected);
        Assert.Equal(400m, month.TotalCollected);
        Assert.Equal(350m, month.TotalOutstanding);
    }
}

public class AuthHandlerTests
{
    [Fact]
    public async Task DemoLogin_CreatesSeededWorkspaceWithTokens()
    {
        using var h = new Harness();
        var hasher = new Kashkool.Infrastructure.Security.Pbkdf2PasswordHasher();
        var handler = new Kashkool.Application.Auth.DemoLoginHandler(h.Db, hasher, h.Tokens);

        var result = await handler.Handle(new Kashkool.Application.Auth.DemoLoginCommand(), default);

        Assert.Equal("test-access-token", result.AccessToken);
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.Equal(6, h.Db.Students.Count());
        Assert.Single(h.Db.Workspaces);
    }

    [Fact]
    public async Task Refresh_RotatesAndRevokesTheOldToken()
    {
        using var h = new Harness();
        var hasher = new Kashkool.Infrastructure.Security.Pbkdf2PasswordHasher();
        var demo = await new Kashkool.Application.Auth.DemoLoginHandler(h.Db, hasher, h.Tokens)
            .Handle(new Kashkool.Application.Auth.DemoLoginCommand(), default);

        var refresh = new Kashkool.Application.Auth.RefreshHandler(h.Db, h.Tokens);
        var rotated = await refresh.Handle(new Kashkool.Application.Auth.RefreshCommand(demo.RefreshToken), default);

        Assert.NotEqual(demo.RefreshToken, rotated.RefreshToken);
        await Assert.ThrowsAsync<DomainException>(() =>
            refresh.Handle(new Kashkool.Application.Auth.RefreshCommand(demo.RefreshToken), default));
    }
}
