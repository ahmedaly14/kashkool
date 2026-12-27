using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

/// <summary>A monthly fee payment for one student.</summary>
public sealed class Payment : Entity
{
    private Payment() { }

    private Payment(Guid workspaceId, Guid studentId, int year, int month, decimal amount)
    {
        WorkspaceId = workspaceId;
        StudentId = studentId;
        Year = year;
        Month = month;
        Amount = amount;
        PaidAt = DateTimeOffset.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }
    public Guid StudentId { get; private set; }
    public int Year { get; private set; }
    public int Month { get; private set; }
    public decimal Amount { get; private set; }
    public DateTimeOffset PaidAt { get; private set; }

    public string Period => $"{Year:D4}-{Month:D2}";

    public static Payment Create(Guid workspaceId, Guid studentId, int year, int month, decimal amount)
    {
        if (workspaceId == Guid.Empty) throw new DomainException("المجموعة مطلوبة.");
        if (studentId == Guid.Empty) throw new DomainException("الطالب مطلوب.");
        if (year < 2000 || year > 2100) throw new DomainException("السنة مش صحيحة.");
        if (month is < 1 or > 12) throw new DomainException("الشهر مش صحيح.");
        if (amount <= 0) throw new DomainException("المبلغ لازم يكون أكبر من صفر.");
        return new Payment(workspaceId, studentId, year, month, decimal.Round(amount, 2));
    }
}
