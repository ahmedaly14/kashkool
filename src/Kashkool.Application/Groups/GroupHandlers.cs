using System.Globalization;
using FluentValidation;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Groups;

internal static class DayLabels
{
    private static readonly Dictionary<DayOfWeek, string> Arabic = new()
    {
        [DayOfWeek.Saturday] = "السبت",
        [DayOfWeek.Sunday] = "الأحد",
        [DayOfWeek.Monday] = "الاتنين",
        [DayOfWeek.Tuesday] = "التلات",
        [DayOfWeek.Wednesday] = "الأربع",
        [DayOfWeek.Thursday] = "الخميس",
        [DayOfWeek.Friday] = "الجمعة"
    };

    public static string Label(string daysCsv)
        => string.Join("، ", (daysCsv ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => Enum.TryParse<DayOfWeek>(value, out var day) && Arabic.TryGetValue(day, out var label) ? label : value));

    public static IReadOnlyList<DayOfWeek> Parse(IEnumerable<string>? days)
    {
        if (days is null) return Array.Empty<DayOfWeek>();
        var parsed = new List<DayOfWeek>();
        foreach (var value in days)
        {
            if (Enum.TryParse<DayOfWeek>(value, true, out var day)) parsed.Add(day);
            else if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number is >= 0 and <= 6)
                parsed.Add((DayOfWeek)number);
        }
        return parsed.Distinct().ToList();
    }

    public static TimeOnly ParseTime(string value)
    {
        if (TimeOnly.TryParse(value, CultureInfo.InvariantCulture, out var time)) return time;
        if (TimeOnly.TryParse(value, CultureInfo.CurrentCulture, out time)) return time;
        throw new DomainException("ميعاد المجموعة مش صحيح.");
    }
}

public sealed record GetGroupsQuery : IRequest<IReadOnlyList<GroupDto>>;

public sealed class GetGroupsHandler : IRequestHandler<GetGroupsQuery, IReadOnlyList<GroupDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetGroupsHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<GroupDto>> Handle(GetGroupsQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var groups = await _db.Groups.Where(g => g.WorkspaceId == workspaceId && g.IsActive).ToListAsync(ct);
        var counts = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive && s.GroupId != null)
            .GroupBy(s => s.GroupId!.Value)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return groups
            .OrderBy(g => g.StartTime)
            .Select(g => new GroupDto(
                g.Id,
                g.Name,
                g.DaysCsv,
                DayLabels.Label(g.DaysCsv),
                g.StartTime,
                counts.FirstOrDefault(c => c.GroupId == g.Id)?.Count ?? 0,
                g.IsActive))
            .ToList();
    }
}

public sealed record CreateGroupCommand(string Name, IReadOnlyList<string> Days, string StartTime) : IRequest<GroupDto>;

public sealed class CreateGroupValidator : AbstractValidator<CreateGroupCommand>
{
    public CreateGroupValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("اسم المجموعة مطلوب.").MaximumLength(Group.MaxNameLength).WithMessage("اسم المجموعة طويل أوي.");
        RuleFor(x => x.Days).NotEmpty().WithMessage("اختار يوم واحد على الأقل للمجموعة.");
        RuleFor(x => x.StartTime).NotEmpty().WithMessage("ميعاد المجموعة مطلوب.");
    }
}

public sealed class CreateGroupHandler : IRequestHandler<CreateGroupCommand, GroupDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public CreateGroupHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<GroupDto> Handle(CreateGroupCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var days = DayLabels.Parse(request.Days);
        if (days.Count == 0) throw new DomainException("اختار يوم واحد على الأقل للمجموعة.");

        var group = Group.Create(workspaceId, request.Name, days, DayLabels.ParseTime(request.StartTime));
        _db.Groups.Add(group);
        await _db.SaveChangesAsync(ct);

        return new GroupDto(group.Id, group.Name, group.DaysCsv, DayLabels.Label(group.DaysCsv), group.StartTime, 0, group.IsActive);
    }
}

public sealed record UpdateGroupCommand(Guid GroupId, string Name, IReadOnlyList<string> Days, string StartTime) : IRequest<GroupDto>;

public sealed class UpdateGroupHandler : IRequestHandler<UpdateGroupCommand, GroupDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public UpdateGroupHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<GroupDto> Handle(UpdateGroupCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == request.GroupId && g.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("المجموعة مش موجودة.");

        group.Update(request.Name, DayLabels.Parse(request.Days), DayLabels.ParseTime(request.StartTime));
        await _db.SaveChangesAsync(ct);

        var count = await _db.Students.CountAsync(s => s.GroupId == group.Id && s.IsActive, ct);
        return new GroupDto(group.Id, group.Name, group.DaysCsv, DayLabels.Label(group.DaysCsv), group.StartTime, count, group.IsActive);
    }
}

public sealed record DeleteGroupCommand(Guid GroupId) : IRequest<bool>;

public sealed class DeleteGroupHandler : IRequestHandler<DeleteGroupCommand, bool>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public DeleteGroupHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(DeleteGroupCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == request.GroupId && g.WorkspaceId == workspaceId, ct);
        if (group is null) return false;
        group.Deactivate();
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
