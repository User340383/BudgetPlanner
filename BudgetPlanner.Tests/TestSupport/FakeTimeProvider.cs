namespace BudgetPlanner.Tests.TestSupport;

// A fixed "today" for testing date-dependent logic (budget projections, overdue checks)
// deterministically, instead of depending on whatever date the test happens to run on.
// LocalTimeZone is pinned to UTC so GetLocalNow() returns exactly the given date with no
// timezone-offset surprises.
public sealed class FakeTimeProvider(DateOnly today) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() =>
        new(today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
