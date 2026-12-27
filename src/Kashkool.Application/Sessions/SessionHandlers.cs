using FluentValidation;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Sessions;

public sealed record GetSessionQuery(Guid? GroupId, DateOnly Date) : IRequest<SessionDto>;

public sealed class GetSessionHandler : IRequestHandler<GetSessionQuery, SessionDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetSessionHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<SessionDto> Handle(GetSessionQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var groups = await SessionResolver.ResolveAsync(_db, workspaceId, request.Date, ct);
        var group = SessionResolver.Pick(groups, request.GroupId);

        var students = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive && s.GroupId == group.Id)
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name })
            .ToListAsync(ct);

        var session = await _db.Sessions
            .Include(s => s.Attendance)
            .FirstOrDefaultAsync(s => s.WorkspaceId == workspaceId && s.GroupId == group.Id && s.Date == request.Date, ct);

        var present = session?.Attendance.Where(a => a.IsPresent).Select(a => a.StudentId).ToHashSet() ?? new HashSet<Guid>();

        var rows = students.Select(s => new SessionStudentDto(s.Id, s.Name, present.Contains(s.Id))).ToList();
        return new SessionDto(group.Id, group.Name, request.Date, rows, groups);
    }
}

public sealed record SaveSessionCommand(Guid GroupId, DateOnly Date, IReadOnlyList<Guid> PresentStudentIds) : IRequest<SessionDto>;

public sealed class SaveSessionValidator : AbstractValidator<SaveSessionCommand>
{
    public SaveSessionValidator()
    {
        RuleFor(x => x.GroupId).NotEmpty().WithMessage("اختار المجموعة.");
        RuleFor(x => x.Date).Must(d => d.Year is >= 2000 and <= 2100).WithMessage("التاريخ مش صحيح.");
        RuleFor(x => x.PresentStudentIds).NotNull();
    }
}

public sealed class SaveSessionHandler : IRequestHandler<SaveSessionCommand, SessionDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public SaveSessionHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<SessionDto> Handle(SaveSessionCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();

        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == request.GroupId && g.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("المجموعة مش موجودة.");

        var students = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive && s.GroupId == group.Id)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

        var present = request.PresentStudentIds.ToHashSet();
        var unknown = present.Except(students.Select(s => s.Id)).ToList();
        if (unknown.Count != 0) throw new DomainException("فيه طالب مش في المجموعة دي.");

        var session = await _db.Sessions
            .Include(s => s.Attendance)
            .FirstOrDefaultAsync(s => s.WorkspaceId == workspaceId && s.GroupId == group.Id && s.Date == request.Date, ct);

        if (session is null)
        {
            session = Session.Create(workspaceId, group.Id, request.Date);
            _db.Sessions.Add(session);
        }

        session.ReplaceAttendance(students.Select(s => (s.Id, present.Contains(s.Id))));
        await _db.SaveChangesAsync(ct);

        var rows = students.Select(s => new SessionStudentDto(s.Id, s.Name, present.Contains(s.Id))).ToList();
        var groups = await SessionResolver.ResolveAsync(_db, workspaceId, request.Date, ct);
        return new SessionDto(group.Id, group.Name, request.Date, rows, groups);
    }
}

internal static class SessionResolver
{
    /// <summary>Groups that meet on this date, ordered by start time; falls back to every active group.</summary>
    public static async Task<IReadOnlyList<TodayGroupDto>> ResolveAsync(IAppDbContext db, Guid workspaceId, DateOnly date, CancellationToken ct)
    {
        var groups = await db.Groups.Where(g => g.WorkspaceId == workspaceId && g.IsActive).ToListAsync(ct);
        var counts = await db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive && s.GroupId != null)
            .GroupBy(s => s.GroupId!.Value)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var today = groups.Where(g => g.MeetsOn(date)).OrderBy(g => g.StartTime).ToList();
        var selected = today.Count > 0 ? today : groups.OrderBy(g => g.StartTime).ToList();

        return selected
            .Select(g => new TodayGroupDto(g.Id, g.Name, g.StartTime, counts.FirstOrDefault(c => c.GroupId == g.Id)?.Count ?? 0))
            .ToList();
    }

    public static TodayGroupDto Pick(IReadOnlyList<TodayGroupDto> groups, Guid? groupId)
    {
        if (groups.Count == 0) throw new DomainException("مفيش مجموعات لسه. اعمل مجموعة الأول.");
        if (groupId is { } id)
        {
            var chosen = groups.FirstOrDefault(g => g.Id == id);
            if (chosen is not null) return chosen;
        }
        return groups[0];
    }
}
