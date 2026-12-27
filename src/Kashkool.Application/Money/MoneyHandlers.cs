using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Money;

/// <summary>Expected against collected, per group and overall, for one month.</summary>
public sealed record GetMoneyQuery(int Year, int Month) : IRequest<MoneyDto>;

public sealed class GetMoneyHandler : IRequestHandler<GetMoneyQuery, MoneyDto>
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _user;

    public GetMoneyHandler(IAppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<MoneyDto> Handle(GetMoneyQuery request, CancellationToken ct)
    {
        var workspaceId = _user.WorkspaceId ?? throw new UnauthorizedAccessException();

        var students = await _db.Students
            .Where(s => s.WorkspaceId == workspaceId && s.IsActive)
            .ToListAsync(ct);
        var groups = await _db.Groups.Where(g => g.WorkspaceId == workspaceId).ToListAsync(ct);
        var payments = await _db.Payments
            .Where(p => p.WorkspaceId == workspaceId && p.Year == request.Year && p.Month == request.Month)
            .ToListAsync(ct);

        var rows = groups
            .Where(g => g.IsActive)
            .Select(g =>
            {
                var inGroup = students.Where(s => s.GroupId == g.Id).ToList();
                var expected = inGroup.Sum(s => s.MonthlyFee);
                var collected = inGroup.Sum(s => payments.Where(p => p.StudentId == s.Id).Sum(p => p.Amount));
                return new GroupMoneyDto(g.Id, g.Name, expected, collected);
            })
            .ToList();

        var unassigned = students.Where(s => s.GroupId is null || groups.All(g => g.Id != s.GroupId)).ToList();
        if (unassigned.Count > 0)
        {
            rows.Add(new GroupMoneyDto(Guid.Empty, "من غير مجموعة",
                unassigned.Sum(s => s.MonthlyFee),
                unassigned.Sum(s => payments.Where(p => p.StudentId == s.Id).Sum(p => p.Amount))));
        }

        return new MoneyDto(request.Year, request.Month,
            rows.Sum(r => r.Expected),
            rows.Sum(r => r.Collected),
            rows);
    }
}
