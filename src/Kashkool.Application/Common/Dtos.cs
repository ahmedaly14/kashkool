namespace Kashkool.Application.Common;

public sealed record StudentDto(Guid Id, string Name, string? ParentPhone, decimal MonthlyFee, bool IsActive, Guid? GroupId, string? GroupName);

public sealed record SessionStudentDto(Guid Id, string Name, bool IsPresent);

public sealed record TodayGroupDto(Guid Id, string Name, TimeOnly StartTime, int StudentCount);

public sealed record SessionDto(
    Guid GroupId,
    string GroupName,
    DateOnly Date,
    IReadOnlyList<SessionStudentDto> Students,
    IReadOnlyList<TodayGroupDto> TodayGroups)
{
    public int PresentCount => Students.Count(s => s.IsPresent);
    public int TotalCount => Students.Count;
}

public sealed record MonthRowDto(Guid StudentId, string Name, string? ParentPhone, decimal Fee, bool Paid, decimal PaidAmount);

public sealed record MonthDto(
    int Year,
    int Month,
    decimal TotalExpected,
    decimal TotalCollected,
    IReadOnlyList<MonthRowDto> Rows)
{
    public decimal TotalOutstanding => TotalExpected - TotalCollected;
}

public sealed record AuthResult(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt, string Email, string WorkspaceName);

public sealed record GroupDto(Guid Id, string Name, string DaysCsv, string DaysLabel, TimeOnly StartTime, int StudentCount, bool IsActive);

public sealed record ExamDto(Guid Id, Guid GroupId, string Title, DateOnly Date, decimal MaxScore, int GradedCount, int StudentCount);

public sealed record GradeEntryDto(Guid StudentId, string Name, decimal? Score);

public sealed record ExamDetailDto(ExamDto Exam, IReadOnlyList<GradeEntryDto> Entries);

public sealed record ProgressPointDto(DateOnly Date, string Title, decimal Score, decimal MaxScore, double Percent);

public sealed record StudentProgressDto(Guid StudentId, string Name, IReadOnlyList<ProgressPointDto> Points, double AveragePercent);

public sealed record ParentAttendanceDto(DateOnly Date, bool Present);

public sealed record ParentGradeDto(string Title, DateOnly Date, decimal Score, decimal MaxScore);

public sealed record ParentViewDto(
    string StudentName,
    string GroupName,
    decimal MonthlyFee,
    decimal OwedThisMonth,
    int Absences,
    int MakeUps,
    IReadOnlyList<ParentAttendanceDto> Attendance,
    IReadOnlyList<ParentGradeDto> Grades);

public sealed record BalanceDto(Guid StudentId, string Name, int Absences, int MakeUps, int SessionsOwed);

public sealed record GroupMoneyDto(Guid GroupId, string GroupName, decimal Expected, decimal Collected);

public sealed record MoneyDto(
    int Year,
    int Month,
    decimal Expected,
    decimal Collected,
    IReadOnlyList<GroupMoneyDto> Groups)
{
    public decimal Outstanding => Expected - Collected;
}
