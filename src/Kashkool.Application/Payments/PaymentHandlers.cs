using FluentValidation;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Payments;

public sealed record GetMonthQuery(int Year, int Month) : IRequest<MonthDto>;

public sealed class GetMonthHandler : IRequestHandler<GetMonthQuery, MonthDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetMonthHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<MonthDto> Handle(GetMonthQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();
        return await MonthViewBuilder.BuildAsync(_db, workspaceId, request.Year, request.Month, ct);
    }
}

internal static class MonthViewBuilder
{
    public static async Task<MonthDto> BuildAsync(IAppDbContext db, Guid workspaceId, int year, int month, CancellationToken ct)
    {
        var students = await db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

        var payments = await db.Payments
            .Where(p => p.WorkspaceId == workspaceId && p.Year == year && p.Month == month)
            .ToListAsync(ct);

        var rows = students.Select(s =>
        {
            var paid = payments.Where(p => p.StudentId == s.Id).Sum(p => p.Amount);
            return new MonthRowDto(s.Id, s.Name, s.ParentPhone, s.MonthlyFee, paid > 0, paid);
        }).ToList();

        return new MonthDto(
            year,
            month,
            rows.Sum(r => r.Fee),
            rows.Sum(r => r.PaidAmount),
            rows);
    }
}

public sealed record SetPaymentCommand(Guid StudentId, int Year, int Month, bool Paid) : IRequest<MonthDto>;

public sealed class SetPaymentValidator : AbstractValidator<SetPaymentCommand>
{
    public SetPaymentValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty().WithMessage("الطالب مطلوب.");
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).WithMessage("السنة مش صحيحة.");
        RuleFor(x => x.Month).InclusiveBetween(1, 12).WithMessage("الشهر مش صحيح.");
    }
}

public sealed class SetPaymentHandler : IRequestHandler<SetPaymentCommand, MonthDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;
    public SetPaymentHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<MonthDto> Handle(SetPaymentCommand request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId && s.WorkspaceId == workspaceId, ct)
            ?? throw new DomainException("الطالب مش موجود.");

        var existing = await _db.Payments
            .Where(p => p.StudentId == student.Id && p.Year == request.Year && p.Month == request.Month)
            .ToListAsync(ct);

        if (request.Paid && existing.Count == 0)
        {
            var amount = student.MonthlyFee > 0 ? student.MonthlyFee : 1m;
            _db.Payments.Add(Payment.Create(workspaceId, student.Id, request.Year, request.Month, amount));
        }
        else if (!request.Paid && existing.Count > 0)
        {
            _db.Payments.RemoveRange(existing);
        }

        await _db.SaveChangesAsync(ct);
        return await MonthViewBuilder.BuildAsync(_db, workspaceId, request.Year, request.Month, ct);
    }
}
