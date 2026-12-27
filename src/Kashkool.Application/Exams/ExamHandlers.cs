using FluentValidation;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Exams;

public sealed record CreateExamCommand(Guid GroupId, string Title, DateOnly Date, decimal MaxScore) : IRequest<ExamDto>;

public sealed class CreateExamValidator : AbstractValidator<CreateExamCommand>
{
    public CreateExamValidator()
    {
        RuleFor(x => x.GroupId).NotEmpty().WithMessage("اختار المجموعة.");
        RuleFor(x => x.Title).NotEmpty().WithMessage("اسم الامتحان مطلوب.").MaximumLength(80).WithMessage("اسم الامتحان طويل أوي.");
        RuleFor(x => x.MaxScore).GreaterThan(0).WithMessage("الدرجة النهائية لازم تكون أكبر من صفر.");
    }
}

public sealed class CreateExamHandler : IRequestHandler<CreateExamCommand, ExamDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public CreateExamHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<ExamDto> Handle(CreateExamCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        if (!await _db.Groups.AnyAsync(g => g.Id == request.GroupId && g.WorkspaceId == workspaceId, ct))
            throw new DomainException("المجموعة مش موجودة.");

        var exam = Exam.Create(workspaceId, request.GroupId, request.Title, request.Date, request.MaxScore);
        _db.Exams.Add(exam);
        await _db.SaveChangesAsync(ct);

        var studentCount = await _db.Students.CountAsync(s => s.GroupId == exam.GroupId && s.IsActive, ct);
        return new ExamDto(exam.Id, exam.GroupId, exam.Title, exam.Date, exam.MaxScore, 0, studentCount);
    }
}

public sealed record GetExamsQuery(Guid? GroupId) : IRequest<IReadOnlyList<ExamDto>>;

public sealed class GetExamsHandler : IRequestHandler<GetExamsQuery, IReadOnlyList<ExamDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetExamsHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<ExamDto>> Handle(GetExamsQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var query = _db.Exams.Where(e => e.WorkspaceId == workspaceId);
        if (request.GroupId is { } groupId) query = query.Where(e => e.GroupId == groupId);

        var exams = await query.OrderByDescending(e => e.Date).ToListAsync(ct);
        var graded = await _db.Grades
            .Where(g => exams.Select(e => e.Id).Contains(g.ExamId))
            .GroupBy(g => g.ExamId)
            .Select(g => new { ExamId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var counts = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive && s.GroupId != null)
            .GroupBy(s => s.GroupId!.Value)
            .Select(g => new { GroupId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return exams.Select(e => new ExamDto(
            e.Id, e.GroupId, e.Title, e.Date, e.MaxScore,
            graded.FirstOrDefault(x => x.ExamId == e.Id)?.Count ?? 0,
            counts.FirstOrDefault(c => c.GroupId == e.GroupId)?.Count ?? 0)).ToList();
    }
}

public sealed record GetExamQuery(Guid ExamId) : IRequest<ExamDetailDto>;

public sealed class GetExamHandler : IRequestHandler<GetExamQuery, ExamDetailDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetExamHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<ExamDetailDto> Handle(GetExamQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var exam = await _db.Exams.FirstOrDefaultAsync(e => e.Id == request.ExamId && e.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الامتحان مش موجود.");

        var students = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive && s.GroupId == exam.GroupId)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);
        var grades = await _db.Grades.Where(g => g.ExamId == exam.Id).ToListAsync(ct);

        var entries = students.Select(s => new GradeEntryDto(
            s.Id, s.Name, grades.FirstOrDefault(g => g.StudentId == s.Id)?.Score)).ToList();

        var dto = new ExamDto(exam.Id, exam.GroupId, exam.Title, exam.Date, exam.MaxScore, grades.Count, students.Count);
        return new ExamDetailDto(dto, entries);
    }
}

public sealed record SetGradeCommand(Guid ExamId, Guid StudentId, decimal? Score) : IRequest<ExamDetailDto>;

public sealed class SetGradeValidator : AbstractValidator<SetGradeCommand>
{
    public SetGradeValidator()
    {
        RuleFor(x => x.ExamId).NotEmpty().WithMessage("الامتحان مطلوب.");
        RuleFor(x => x.StudentId).NotEmpty().WithMessage("الطالب مطلوب.");
        RuleFor(x => x.Score).GreaterThanOrEqualTo(0).When(x => x.Score.HasValue).WithMessage("الدرجة مش ممكن تكون بالسالب.");
    }
}

public sealed class SetGradeHandler : IRequestHandler<SetGradeCommand, ExamDetailDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public SetGradeHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<ExamDetailDto> Handle(SetGradeCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var exam = await _db.Exams.FirstOrDefaultAsync(e => e.Id == request.ExamId && e.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الامتحان مش موجود.");
        if (!await _db.Students.AnyAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct))
            throw new DomainException("الطالب مش موجود.");

        var existing = await _db.Grades.FirstOrDefaultAsync(g => g.ExamId == exam.Id && g.StudentId == request.StudentId, ct);

        if (request.Score is null)
        {
            if (existing is not null) _db.Grades.Remove(existing);
        }
        else if (existing is null)
        {
            _db.Grades.Add(Grade.Create(exam.Id, request.StudentId, request.Score.Value, exam.MaxScore));
        }
        else
        {
            existing.Update(request.Score.Value, exam.MaxScore);
        }

        await _db.SaveChangesAsync(ct);
        return await new GetExamHandler(_db, _user).Handle(new GetExamQuery(exam.Id), ct);
    }
}

public sealed record GetStudentProgressQuery(Guid StudentId) : IRequest<StudentProgressDto>;

public sealed class GetStudentProgressHandler : IRequestHandler<GetStudentProgressQuery, StudentProgressDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetStudentProgressHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<StudentProgressDto> Handle(GetStudentProgressQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الطالب مش موجود.");

        var points = await (
            from grade in _db.Grades
            join exam in _db.Exams on grade.ExamId equals exam.Id
            where grade.StudentId == student.Id && exam.WorkspaceId == workspaceId
            orderby exam.Date
            select new ProgressPointDto(exam.Date, exam.Title, grade.Score, exam.MaxScore,
                exam.MaxScore == 0 ? 0 : (double)(grade.Score / exam.MaxScore) * 100))
            .ToListAsync(ct);

        var average = points.Count == 0 ? 0 : points.Average(p => p.Percent);
        return new StudentProgressDto(student.Id, student.Name, points, Math.Round(average, 1));
    }
}
