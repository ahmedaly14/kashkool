using FluentValidation;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Students;

public sealed record GetStudentsQuery : IRequest<IReadOnlyList<StudentDto>>;

public sealed class GetStudentsHandler : IRequestHandler<GetStudentsQuery, IReadOnlyList<StudentDto>>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetStudentsHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<StudentDto>> Handle(GetStudentsQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var groups = await _db.Groups.Where(g => g.WorkspaceId == workspaceId).ToDictionaryAsync(g => g.Id, g => g.Name, ct);
        var students = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

        return students
            .Select(s => new StudentDto(s.Id, s.Name, s.ParentPhone, s.MonthlyFee, s.IsActive, s.GroupId,
                s.GroupId is { } gid && groups.TryGetValue(gid, out var name) ? name : null))
            .ToList();
    }
}

public sealed record AddStudentCommand(string Name, string? ParentPhone, decimal MonthlyFee, Guid? GroupId) : IRequest<StudentDto>;

public sealed class AddStudentValidator : AbstractValidator<AddStudentCommand>
{
    public AddStudentValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("اسم الطالب مطلوب.").MaximumLength(Student.MaxNameLength).WithMessage("اسم الطالب طويل أوي.");
        RuleFor(x => x.MonthlyFee).GreaterThanOrEqualTo(0).WithMessage("المصاريف مش ممكن تكون بالسالب.").LessThanOrEqualTo(Student.MaxMonthlyFee).WithMessage("المصاريف أكبر من الحد المسموح.");
        RuleFor(x => x.ParentPhone).MaximumLength(20).WithMessage("رقم ولي الأمر طويل أوي.");
    }
}

public sealed class AddStudentHandler : IRequestHandler<AddStudentCommand, StudentDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public AddStudentHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<StudentDto> Handle(AddStudentCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        if (request.GroupId is { } gid && !await _db.Groups.AnyAsync(g => g.Id == gid && g.WorkspaceId == workspaceId, ct))
            throw new DomainException("المجموعة مش موجودة.");

        var student = Student.Create(workspaceId, request.Name, request.ParentPhone, request.MonthlyFee, request.GroupId);
        _db.Students.Add(student);
        await _db.SaveChangesAsync(ct);
        var groupName = request.GroupId is { } id2 ? await _db.Groups.Where(g => g.Id == id2).Select(g => g.Name).FirstOrDefaultAsync(ct) : null;
        return new StudentDto(student.Id, student.Name, student.ParentPhone, student.MonthlyFee, student.IsActive, student.GroupId, groupName);
    }
}

public sealed record RemoveStudentCommand(Guid StudentId) : IRequest<bool>;

public sealed class RemoveStudentHandler : IRequestHandler<RemoveStudentCommand, bool>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public RemoveStudentHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(RemoveStudentCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct);
        if (student is null) return false;
        student.Deactivate();
        await _db.SaveChangesAsync(ct);
        return true;
    }
}

public sealed record UpdateStudentCommand(Guid StudentId, string Name, string? ParentPhone, decimal MonthlyFee, Guid? GroupId) : IRequest<StudentDto>;

public sealed class UpdateStudentValidator : AbstractValidator<UpdateStudentCommand>
{
    public UpdateStudentValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty().WithMessage("الطالب مطلوب.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("اسم الطالب مطلوب.").MaximumLength(Student.MaxNameLength).WithMessage("اسم الطالب طويل أوي.");
        RuleFor(x => x.MonthlyFee).GreaterThanOrEqualTo(0).WithMessage("المصاريف مش ممكن تكون بالسالب.").LessThanOrEqualTo(Student.MaxMonthlyFee).WithMessage("المصاريف أكبر من الحد المسموح.");
    }
}

public sealed class UpdateStudentHandler : IRequestHandler<UpdateStudentCommand, StudentDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public UpdateStudentHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<StudentDto> Handle(UpdateStudentCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الطالب مش موجود.");
        if (request.GroupId is { } gid && !await _db.Groups.AnyAsync(g => g.Id == gid && g.WorkspaceId == workspaceId, ct))
            throw new DomainException("المجموعة مش موجودة.");

        student.Update(request.Name, request.ParentPhone, request.MonthlyFee);
        student.MoveTo(request.GroupId);
        await _db.SaveChangesAsync(ct);
        var groupName = request.GroupId is { } id2 ? await _db.Groups.Where(g => g.Id == id2).Select(g => g.Name).FirstOrDefaultAsync(ct) : null;
        return new StudentDto(student.Id, student.Name, student.ParentPhone, student.MonthlyFee, student.IsActive, student.GroupId, groupName);
    }
}

public sealed record UpdateStudentPhoneCommand(Guid StudentId, string? ParentPhone) : IRequest<StudentDto>;

public sealed class UpdateStudentPhoneHandler : IRequestHandler<UpdateStudentPhoneCommand, StudentDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public UpdateStudentPhoneHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<StudentDto> Handle(UpdateStudentPhoneCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الطالب مش موجود.");

        student.Update(student.Name, request.ParentPhone, student.MonthlyFee);
        await _db.SaveChangesAsync(ct);

        var groupName = student.GroupId is { } gid
            ? await _db.Groups.Where(g => g.Id == gid).Select(g => g.Name).FirstOrDefaultAsync(ct)
            : null;
        return new StudentDto(student.Id, student.Name, student.ParentPhone, student.MonthlyFee, student.IsActive, student.GroupId, groupName);
    }
}
