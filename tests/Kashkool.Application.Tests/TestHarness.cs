using Kashkool.Application.Abstractions;
using Kashkool.Domain.Entities;
using Kashkool.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Tests;

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
    public Guid? WorkspaceId { get; set; }
}

internal sealed class FakeTokenService : ITokenService
{
    public AccessToken CreateAccessToken(AppUser user, Workspace workspace)
        => new("test-access-token", DateTimeOffset.UtcNow.AddHours(1));

    public string CreateRefreshTokenValue() => Guid.NewGuid().ToString("N");
}

/// <summary>In-memory database plus a fake caller, one per test.</summary>
internal sealed class Harness : IDisposable
{
    public AppDbContext Db { get; }
    public FakeCurrentUser User { get; } = new();
    public FakeTokenService Tokens { get; } = new();

    public Harness()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"kashkool-{Guid.NewGuid():N}")
            .Options;
        Db = new AppDbContext(options);
    }

    public Guid SeedWorkspace(string name = "مجموعة السبت")
    {
        var workspace = Workspace.Create(name);
        Db.Workspaces.Add(workspace);
        Db.SaveChanges();
        User.WorkspaceId = workspace.Id;
        User.UserId = Guid.NewGuid();
        return workspace.Id;
    }

    public Group SeedGroup(string name = "مجموعة السبت", params DayOfWeek[] days)
    {
        var group = Group.Create(User.WorkspaceId!.Value, name,
            days.Length == 0 ? new[] { DayOfWeek.Saturday } : days, new TimeOnly(16, 0));
        Db.Groups.Add(group);
        Db.SaveChanges();
        return group;
    }

    public Student SeedStudent(string name, decimal fee, string? phone = null, Guid? groupId = null)
    {
        var student = Student.Create(User.WorkspaceId!.Value, name, phone, fee, groupId);
        Db.Students.Add(student);
        Db.SaveChanges();
        return student;
    }

    public void Dispose() => Db.Dispose();
}
