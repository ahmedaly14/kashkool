using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

public sealed class Student : Entity
{
    public const int MaxNameLength = 60;
    public const decimal MaxMonthlyFee = 100000m;

    private Student() { }

    private Student(Guid workspaceId, string name, string? parentPhone, decimal monthlyFee, Guid? groupId)
    {
        WorkspaceId = workspaceId;
        GroupId = groupId;
        Name = name;
        ParentPhone = parentPhone;
        MonthlyFee = monthlyFee;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }
    public Guid? GroupId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? ParentPhone { get; private set; }
    public decimal MonthlyFee { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Student Create(Guid workspaceId, string name, string? parentPhone, decimal monthlyFee, Guid? groupId = null)
    {
        if (workspaceId == Guid.Empty) throw new DomainException("المجموعة مطلوبة.");
        var clean = ValidateName(name);
        if (monthlyFee < 0) throw new DomainException("المصاريف مش ممكن تكون بالسالب.");
        if (monthlyFee > MaxMonthlyFee) throw new DomainException("المصاريف أكبر من الحد المسموح.");
        return new Student(workspaceId, clean, NormalizePhone(parentPhone), decimal.Round(monthlyFee, 2), groupId);
    }

    public void MoveTo(Guid? groupId) => GroupId = groupId;

    public void Update(string name, string? parentPhone, decimal monthlyFee)
    {
        if (monthlyFee < 0) throw new DomainException("المصاريف مش ممكن تكون بالسالب.");
        if (monthlyFee > MaxMonthlyFee) throw new DomainException("المصاريف أكبر من الحد المسموح.");
        Name = ValidateName(name);
        ParentPhone = NormalizePhone(parentPhone);
        MonthlyFee = decimal.Round(monthlyFee, 2);
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private static string ValidateName(string name)
    {
        var clean = (name ?? string.Empty).Trim();
        if (clean.Length == 0) throw new DomainException("اسم الطالب مطلوب.");
        if (clean.Length > MaxNameLength) throw new DomainException($"اسم الطالب أطول من {MaxNameLength} حرف.");
        return clean;
    }

    /// <summary>Keeps Egyptian numbers in local 01xxxxxxxxx form so wa.me links stay valid.</summary>
    public static string? NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) return null;
        if (digits.StartsWith("0020")) digits = "0" + digits[4..];
        else if (digits.StartsWith("20") && digits.Length == 12) digits = "0" + digits[2..];
        if (digits.Length < 8) throw new DomainException("رقم ولي الأمر مش صحيح.");
        if (digits.Length > 15) throw new DomainException("رقم ولي الأمر طويل أوي.");
        return digits;
    }
}
