using FluentValidation;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.MakeUps;

public sealed record AddMakeUpCommand(Guid StudentId, DateOnly Date, string? Note) : IRequest<bool>;

public sealed class AddMakeUpValidator : AbstractValidator<AddMakeUpCommand>
{
    public AddMakeUpValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty().WithMessage("الطالب مطلوب.");
        RuleFor(x => x.Date).Must(d => d.Year is >= 2000 and <= 2100).WithMessage("التاريخ مش صحيح.");
    }
}

public sealed class AddMakeUpHandler : IRequestHandler<AddMakeUpCommand, bool>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public AddMakeUpHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(AddMakeUpCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        if (!await _db.Students.AnyAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct))
            throw new DomainException("الطالب مش موجود.");

        _db.MakeUps.Add(MakeUp.Create(workspaceId, request.StudentId, request.Date, request.Note));
        await _db.SaveChangesAsync(ct);
        return true;
    }
}

/// <summary>How many sessions each student owes (absences not covered by a make-up).</summary>
public sealed record GetBalancesQuery(Guid? GroupId) : IRequest<IReadOnlyList<BalanceDto>>;

public sealed class GetBalancesHandler : IRequestHandler<GetBalancesQuery, IReadOnlyList<BalanceDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetBalancesHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<BalanceDto>> Handle(GetBalancesQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var studentsQuery = _db.Students.Where(s => s.WorkspaceId == workspaceId && s.IsActive);
        if (request.GroupId is { } groupId) studentsQuery = studentsQuery.Where(s => s.GroupId == groupId);
        var students = await studentsQuery.OrderBy(s => s.Name).ToListAsync(ct);

        var absences = await (
            from record in _db.Sessions.SelectMany(s => s.Attendance)
            join session in _db.Sessions on record.SessionId equals session.Id
            where session.WorkspaceId == workspaceId && !record.IsPresent
            select record.StudentId)
            .GroupBy(id => id)
            .Select(g => new { StudentId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var makeUps = await _db.MakeUps
            .Where(m => m.WorkspaceId == workspaceId)
            .GroupBy(m => m.StudentId)
            .Select(g => new { StudentId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return students.Select(s =>
        {
            var missed = absences.FirstOrDefault(a => a.StudentId == s.Id)?.Count ?? 0;
            var covered = makeUps.FirstOrDefault(m => m.StudentId == s.Id)?.Count ?? 0;
            return new BalanceDto(s.Id, s.Name, missed, covered, Math.Max(0, missed - covered));
        }).ToList();
    }
}
