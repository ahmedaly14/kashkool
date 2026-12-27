using System.Security.Cryptography;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Parent;

/// <summary>Anonymous read-only view a parent opens from a private link. Never exposes other students.</summary>
public sealed record GetParentViewQuery(string Token) : IRequest<ParentViewDto>;

public sealed class GetParentViewHandler : IRequestHandler<GetParentViewQuery, ParentViewDto>
{
    private readonly IAppDbContext _db;

    public GetParentViewHandler(IAppDbContext db) => _db = db;

    public async Task<ParentViewDto> Handle(GetParentViewQuery request, CancellationToken ct)
    {
        var token = (request.Token ?? string.Empty).Trim();
        if (token.Length < ParentLink.MinTokenLength) throw new DomainException("الرابط مش صحيح.");

        var link = await _db.ParentLinks.FirstOrDefaultAsync(l => l.Token == token, ct);
        if (link is null || !link.IsActive) throw new DomainException("الرابط مش صحيح أو اتوقف.");

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == link.StudentId, ct)
            ?? throw new DomainException("الطالب مش موجود.");

        var groupName = student.GroupId is { } groupId
            ? await _db.Groups.Where(g => g.Id == groupId).Select(g => g.Name).FirstOrDefaultAsync(ct) ?? string.Empty
            : string.Empty;

        var attendance = new List<ParentAttendanceDto>();
        if (student.GroupId is { } gid)
        {
            attendance = await (
                from session in _db.Sessions
                join record in _db.Sessions.SelectMany(s => s.Attendance) on session.Id equals record.SessionId
                where session.GroupId == gid && record.StudentId == student.Id
                orderby session.Date descending
                select new ParentAttendanceDto(session.Date, record.IsPresent))
                .Take(30)
                .ToListAsync(ct);
        }

        var grades = await (
            from grade in _db.Grades
            join exam in _db.Exams on grade.ExamId equals exam.Id
            where grade.StudentId == student.Id
            orderby exam.Date descending
            select new ParentGradeDto(exam.Title, exam.Date, grade.Score, exam.MaxScore))
            .Take(20)
            .ToListAsync(ct);

        var absences = attendance.Count(a => !a.Present);
        var makeUps = await _db.MakeUps.CountAsync(m => m.StudentId == student.Id, ct);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthPayments = await _db.Payments
            .Where(p => p.StudentId == student.Id && p.Year == today.Year && p.Month == today.Month)
            .ToListAsync(ct);
        var paidThisMonth = monthPayments.Sum(p => p.Amount);
        var owed = Math.Max(0m, student.MonthlyFee - paidThisMonth);

        return new ParentViewDto(student.Name, groupName, student.MonthlyFee, owed, absences, makeUps, attendance, grades);
    }
}

/// <summary>Owner-only: returns the existing share token for a student or creates one.</summary>
public sealed record GetParentLinkQuery(Guid StudentId) : IRequest<string>;

public sealed class GetParentLinkHandler : IRequestHandler<GetParentLinkQuery, string>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetParentLinkHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<string> Handle(GetParentLinkQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الطالب مش موجود.");

        var existing = await _db.ParentLinks.FirstOrDefaultAsync(l => l.StudentId == student.Id && l.RevokedAt == null, ct);
        if (existing is not null) return existing.Token;

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var link = ParentLink.Create(student.Id, token);
        _db.ParentLinks.Add(link);
        await _db.SaveChangesAsync(ct);
        return link.Token;
    }
}

public sealed record RevokeParentLinkCommand(Guid StudentId) : IRequest<bool>;

public sealed class RevokeParentLinkHandler : IRequestHandler<RevokeParentLinkCommand, bool>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public RevokeParentLinkHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(RevokeParentLinkCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        if (!await _db.Students.AnyAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct)) return false;

        var links = await _db.ParentLinks.Where(l => l.StudentId == request.StudentId && l.RevokedAt == null).ToListAsync(ct);
        foreach (var link in links) link.Revoke();
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
