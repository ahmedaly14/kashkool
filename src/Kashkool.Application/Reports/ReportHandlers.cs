using Kashkool.Application.Abstractions;
using Kashkool.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Reports;

public sealed record ReportAttendanceDto(DateOnly Date, bool Present);

public sealed record ReportGradeDto(string Title, DateOnly Date, decimal Score, decimal MaxScore);

public sealed record StudentReportDto(
    string StudentName,
    string GroupName,
    int Year,
    int Month,
    decimal Fee,
    decimal Paid,
    decimal Owed,
    int Present,
    int Absent,
    int MakeUps,
    IReadOnlyList<ReportAttendanceDto> Attendance,
    IReadOnlyList<ReportGradeDto> Grades);

public sealed record GroupReportRowDto(
    string Name,
    int Present,
    int Absent,
    int MakeUps,
    double AveragePercent,
    decimal Fee,
    decimal Paid);

public sealed record GroupReportDto(
    string GroupName,
    int Year,
    int Month,
    IReadOnlyList<GroupReportRowDto> Rows,
    decimal Expected,
    decimal Collected);

public sealed record GetStudentReportQuery(Guid StudentId, int Year, int Month) : IRequest<StudentReportDto>;

public sealed class GetStudentReportHandler : IRequestHandler<GetStudentReportQuery, StudentReportDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetStudentReportHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<StudentReportDto> Handle(GetStudentReportQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الطالب مش موجود.");

        var groupName = student.GroupId is { } gid
            ? await _db.Groups.Where(g => g.Id == gid).Select(g => g.Name).FirstOrDefaultAsync(ct) ?? string.Empty
            : string.Empty;

        var attendance = await (
            from record in _db.Sessions.SelectMany(s => s.Attendance)
            join session in _db.Sessions on record.SessionId equals session.Id
            where session.WorkspaceId == workspaceId && record.StudentId == student.Id
                  && session.Date.Year == request.Year && session.Date.Month == request.Month
            orderby session.Date
            select new ReportAttendanceDto(session.Date, record.IsPresent))
            .ToListAsync(ct);

        var grades = await (
            from grade in _db.Grades
            join exam in _db.Exams on grade.ExamId equals exam.Id
            where grade.StudentId == student.Id && exam.Date.Year == request.Year && exam.Date.Month == request.Month
            orderby exam.Date
            select new ReportGradeDto(exam.Title, exam.Date, grade.Score, exam.MaxScore))
            .ToListAsync(ct);

        // Summed in memory: SQLite cannot aggregate decimals server-side, Postgres can.
        var monthPayments = await _db.Payments
            .Where(p => p.StudentId == student.Id && p.Year == request.Year && p.Month == request.Month)
            .ToListAsync(ct);
        var paid = monthPayments.Sum(p => p.Amount);

        var makeUps = await _db.MakeUps
            .CountAsync(m => m.StudentId == student.Id && m.Date.Year == request.Year && m.Date.Month == request.Month, ct);

        return new StudentReportDto(
            student.Name, groupName, request.Year, request.Month,
            student.MonthlyFee, paid, Math.Max(0m, student.MonthlyFee - paid),
            attendance.Count(a => a.Present), attendance.Count(a => !a.Present), makeUps,
            attendance, grades);
    }
}

public sealed record GetGroupReportQuery(Guid GroupId, int Year, int Month) : IRequest<GroupReportDto>;

public sealed class GetGroupReportHandler : IRequestHandler<GetGroupReportQuery, GroupReportDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetGroupReportHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<GroupReportDto> Handle(GetGroupReportQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var currentGroup = await _db.Groups.FirstOrDefaultAsync(g => g.Id == request.GroupId && g.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("المجموعة مش موجودة.");

        var students = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive && s.GroupId == currentGroup.Id)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

        var attendance = await (
            from record in _db.Sessions.SelectMany(s => s.Attendance)
            join session in _db.Sessions on record.SessionId equals session.Id
            where session.WorkspaceId == workspaceId && session.GroupId == currentGroup.Id
                  && session.Date.Year == request.Year && session.Date.Month == request.Month
            select new { record.StudentId, record.IsPresent })
            .ToListAsync(ct);

        var grades = await (
            from grade in _db.Grades
            join exam in _db.Exams on grade.ExamId equals exam.Id
            where exam.GroupId == currentGroup.Id && exam.Date.Year == request.Year && exam.Date.Month == request.Month
            select new { grade.StudentId, grade.Score, exam.MaxScore })
            .ToListAsync(ct);

        var payments = await _db.Payments
            .Where(p => p.WorkspaceId == workspaceId && p.Year == request.Year && p.Month == request.Month)
            .ToListAsync(ct);

        var makeUps = await _db.MakeUps
            .Where(m => m.WorkspaceId == workspaceId && m.Date.Year == request.Year && m.Date.Month == request.Month)
            .GroupBy(m => m.StudentId)
            .Select(g => new { StudentId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var rows = students.Select(s =>
        {
            var mine = attendance.Where(a => a.StudentId == s.Id).ToList();
            var myGrades = grades.Where(g => g.StudentId == s.Id).ToList();
            var average = myGrades.Count == 0 ? 0 : myGrades.Average(g => g.MaxScore == 0 ? 0 : (double)(g.Score / g.MaxScore) * 100);
            var paid = payments.Where(p => p.StudentId == s.Id).Sum(p => p.Amount);
            return new GroupReportRowDto(
                s.Name,
                mine.Count(a => a.IsPresent),
                mine.Count(a => !a.IsPresent),
                makeUps.FirstOrDefault(m => m.StudentId == s.Id)?.Count ?? 0,
                Math.Round(average, 1),
                s.MonthlyFee,
                paid);
        }).ToList();

        return new GroupReportDto(currentGroup.Name, request.Year, request.Month, rows,
            rows.Sum(r => r.Fee), rows.Sum(r => r.Paid));
    }
}
