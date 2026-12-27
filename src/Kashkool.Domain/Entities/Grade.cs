using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

public sealed class Grade : Entity
{
    private Grade() { }

    private Grade(Guid examId, Guid studentId, decimal score)
    {
        ExamId = examId;
        StudentId = studentId;
        Score = score;
        RecordedAt = DateTimeOffset.UtcNow;
    }

    public Guid ExamId { get; private set; }
    public Guid StudentId { get; private set; }
    public decimal Score { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }

    public static Grade Create(Guid examId, Guid studentId, decimal score, decimal maxScore)
    {
        if (examId == Guid.Empty) throw new DomainException("الامتحان مطلوب.");
        if (studentId == Guid.Empty) throw new DomainException("الطالب مطلوب.");
        if (score < 0) throw new DomainException("الدرجة مش ممكن تكون بالسالب.");
        if (score > maxScore) throw new DomainException($"الدرجة أكبر من النهائية ({maxScore}).");
        return new Grade(examId, studentId, decimal.Round(score, 2));
    }

    public void Update(decimal score, decimal maxScore)
    {
        if (score < 0) throw new DomainException("الدرجة مش ممكن تكون بالسالب.");
        if (score > maxScore) throw new DomainException($"الدرجة أكبر من النهائية ({maxScore}).");
        Score = decimal.Round(score, 2);
        RecordedAt = DateTimeOffset.UtcNow;
    }
}
