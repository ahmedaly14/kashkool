using Kashkool.Domain.Common;

namespace Kashkool.Domain.Entities;

/// <summary>A teaching group: its own days, time and student list.</summary>
public sealed class Group : Entity
{
    public const int MaxNameLength = 60;

    private Group() { }

    private Group(Guid workspaceId, string name, IReadOnlyCollection<DayOfWeek> days, TimeOnly startTime)
    {
        WorkspaceId = workspaceId;
        Name = name;
        DaysCsv = ToCsv(days);
        StartTime = startTime;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>Stored as "Saturday,Monday" so the column stays readable in any database.</summary>
    public string DaysCsv { get; private set; } = string.Empty;

    public TimeOnly StartTime { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<DayOfWeek> Days => Parse(DaysCsv);

    public static Group Create(Guid workspaceId, string name, IReadOnlyCollection<DayOfWeek> days, TimeOnly startTime)
    {
        if (workspaceId == Guid.Empty) throw new DomainException("المجموعة مطلوبة.");
        var clean = ValidateName(name);
        if (days is null || days.Count == 0) throw new DomainException("اختار يوم واحد على الأقل للمجموعة.");
        return new Group(workspaceId, clean, days.Distinct().ToList(), startTime);
    }

    public void Update(string name, IReadOnlyCollection<DayOfWeek> days, TimeOnly startTime)
    {
        if (days is null || days.Count == 0) throw new DomainException("اختار يوم واحد على الأقل للمجموعة.");
        Name = ValidateName(name);
        DaysCsv = ToCsv(days.Distinct());
        StartTime = startTime;
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    public bool MeetsOn(DateOnly date) => Days.Contains(date.DayOfWeek);

    private static string ValidateName(string name)
    {
        var clean = (name ?? string.Empty).Trim();
        if (clean.Length == 0) throw new DomainException("اسم المجموعة مطلوب.");
        if (clean.Length > MaxNameLength) throw new DomainException($"اسم المجموعة أطول من {MaxNameLength} حرف.");
        return clean;
    }

    private static string ToCsv(IEnumerable<DayOfWeek> days)
        => string.Join(',', days.OrderBy(d => ((int)d + 6) % 7).Select(d => d.ToString()));

    private static IReadOnlyList<DayOfWeek> Parse(string csv)
        => (csv ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => Enum.TryParse<DayOfWeek>(value, out var day) ? day : (DayOfWeek?)null)
            .Where(day => day is not null)
            .Select(day => day!.Value)
            .ToList();
}
