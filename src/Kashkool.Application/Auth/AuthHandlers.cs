using FluentValidation;
using Kashkool.Application.Abstractions;
using Kashkool.Application.Common;
using Kashkool.Domain.Common;
using Kashkool.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Kashkool.Application.Auth;

internal static class TokenIssuer
{
    public static async Task<AuthResult> IssueAsync(IAppDbContext db, ITokenService tokens, AppUser user, Workspace workspace, CancellationToken ct)
    {
        var access = tokens.CreateAccessToken(user, workspace);
        var refresh = RefreshToken.Issue(user.Id, tokens.CreateRefreshTokenValue(), DateTimeOffset.UtcNow.AddDays(30));
        db.RefreshTokens.Add(refresh);
        await db.SaveChangesAsync(ct);
        return new AuthResult(access.Value, refresh.Token, access.ExpiresAt, user.Email, workspace.Name);
    }
}

public sealed record RegisterCommand(string Email, string Password, string WorkspaceName) : IRequest<AuthResult>;

public sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Email).NotEmpty().WithMessage("البريد الإلكتروني مطلوب.").EmailAddress().WithMessage("البريد الإلكتروني مش صحيح.");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).WithMessage("كلمة السر لازم 8 حروف على الأقل.");
        RuleFor(x => x.WorkspaceName).NotEmpty().WithMessage("اسم المجموعة مطلوب.").MaximumLength(80).WithMessage("اسم المجموعة طويل أوي.");
    }
}

public sealed class RegisterHandler : IRequestHandler<RegisterCommand, AuthResult>
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;

    public RegisterHandler(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
    }

    public async Task<AuthResult> Handle(RegisterCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new DomainException("البريد ده مسجّل بالفعل.");

        var workspace = Workspace.Create(request.WorkspaceName);
        var user = AppUser.Create(email, _hasher.Hash(request.Password), workspace.Id);
        _db.Workspaces.Add(workspace);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return await TokenIssuer.IssueAsync(_db, _tokens, user, workspace, ct);
    }
}

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResult>;

public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(x => x.Email).NotEmpty();
        RuleFor(x => x.Password).NotEmpty().WithMessage("كلمة السر مطلوبة.");
    }
}

public sealed class LoginHandler : IRequestHandler<LoginCommand, AuthResult>
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;

    public LoginHandler(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
    }

    public async Task<AuthResult> Handle(LoginCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            throw new DomainException("البريد أو كلمة السر مش صح.");

        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == user.WorkspaceId, ct);
        return await TokenIssuer.IssueAsync(_db, _tokens, user, workspace, ct);
    }
}

public sealed record RefreshCommand(string RefreshToken) : IRequest<AuthResult>;

public sealed class RefreshValidator : AbstractValidator<RefreshCommand>
{
    public RefreshValidator() => RuleFor(x => x.RefreshToken).NotEmpty().WithMessage("التوكن مطلوب.");
}

public sealed class RefreshHandler : IRequestHandler<RefreshCommand, AuthResult>
{
    private readonly IAppDbContext _db;
    private readonly ITokenService _tokens;

    public RefreshHandler(IAppDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<AuthResult> Handle(RefreshCommand request, CancellationToken ct)
    {
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == request.RefreshToken, ct);
        if (stored is null || !stored.IsActive) throw new DomainException("التوكن منتهي، سجّل الدخول تاني.");

        var user = await _db.Users.FirstAsync(u => u.Id == stored.UserId, ct);
        var workspace = await _db.Workspaces.FirstAsync(w => w.Id == user.WorkspaceId, ct);
        stored.Revoke();
        return await TokenIssuer.IssueAsync(_db, _tokens, user, workspace, ct);
    }
}

/// <summary>Creates a throw-away workspace with sample data so the app is usable the second it loads.</summary>
public sealed record DemoLoginCommand : IRequest<AuthResult>;

public sealed class DemoLoginHandler : IRequestHandler<DemoLoginCommand, AuthResult>
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;

    public DemoLoginHandler(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
    }

    public async Task<AuthResult> Handle(DemoLoginCommand request, CancellationToken ct)
    {
        var workspace = Workspace.Create("مجموعة تجريبية", isDemo: true);
        var email = $"demo-{Guid.NewGuid():N}"[..13] + "@kashkool.local";
        var user = AppUser.Create(email, _hasher.Hash(Guid.NewGuid().ToString("N")), workspace.Id);
        _db.Workspaces.Add(workspace);
        _db.Users.Add(user);

        // Placeholder mobiles: the subscriber part is all zeros, so these are not real
        // Egyptian numbers. They exist so the WhatsApp reminder is demonstrable.
        var saturday = Group.Create(workspace.Id, "مجموعة السبت والاتنين",
            new[] { DayOfWeek.Saturday, DayOfWeek.Monday }, new TimeOnly(16, 0));
        var tuesday = Group.Create(workspace.Id, "مجموعة التلات والخميس",
            new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }, new TimeOnly(18, 0));
        var friday = Group.Create(workspace.Id, "مجموعة الجمعة",
            new[] { DayOfWeek.Friday }, new TimeOnly(11, 0));
        _db.Groups.AddRange(saturday, tuesday, friday);

        var seed = new (string Name, decimal Fee, string Phone, Guid GroupId)[]
        {
            ("يوسف محمد", 400m, "01000000001", saturday.Id),
            ("مريم أحمد", 350m, "01100000002", saturday.Id),
            ("عمر خالد", 400m, "01200000003", tuesday.Id),
            ("سلمى حسن", 300m, "01500000004", tuesday.Id),
            ("زياد فتحي", 450m, "01000000005", friday.Id),
            ("نور الدين", 350m, "01100000006", friday.Id)
        };

        var students = seed.Select(s => Student.Create(workspace.Id, s.Name, s.Phone, s.Fee, s.GroupId)).ToList();
        _db.Students.AddRange(students);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lastMonth = today.AddMonths(-1);
        foreach (var student in students.Take(4))
            _db.Payments.Add(Payment.Create(workspace.Id, student.Id, lastMonth.Year, lastMonth.Month, student.MonthlyFee));
        _db.Payments.Add(Payment.Create(workspace.Id, students[0].Id, today.Year, today.Month, students[0].MonthlyFee));

        var past = Session.Create(workspace.Id, saturday.Id, today.AddDays(-2));
        past.ReplaceAttendance(students.Take(2).Select((s, i) => (s.Id, i % 2 == 0)));
        _db.Sessions.Add(past);

        var exam = Exam.Create(workspace.Id, saturday.Id, "امتحان الوحدة الأولى", today.AddDays(-5), 20m);
        _db.Exams.Add(exam);
        _db.Grades.Add(Grade.Create(exam.Id, students[0].Id, 17m, 20m));
        _db.Grades.Add(Grade.Create(exam.Id, students[1].Id, 14m, 20m));

        _db.MakeUps.Add(MakeUp.Create(workspace.Id, students[1].Id, today.AddDays(-3), "حصة تعويض"));

        await _db.SaveChangesAsync(ct);
        return await TokenIssuer.IssueAsync(_db, _tokens, user, workspace, ct);
    }
}
