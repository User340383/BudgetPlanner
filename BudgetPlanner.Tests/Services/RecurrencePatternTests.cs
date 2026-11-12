using BudgetPlanner.Models;
using BudgetPlanner.Services;

namespace BudgetPlanner.Tests.Services;

public class RecurrencePatternTests
{
    [Fact]
    public void NextOccurrenceOnOrAfter_AnchorAlreadyOnOrAfter_ReturnsAnchorUnchanged()
    {
        var anchor = new DateOnly(2026, 12, 1);
        var result = RecurrencePattern.NextOccurrenceOnOrAfter(anchor, BillFrequency.Monthly, new DateOnly(2026, 11, 10));

        Assert.Equal(anchor, result);
    }

    [Fact]
    public void NextOccurrenceOnOrAfter_AnchorExactlyEqualToTarget_ReturnsAnchor()
    {
        var anchor = new DateOnly(2026, 11, 10);
        var result = RecurrencePattern.NextOccurrenceOnOrAfter(anchor, BillFrequency.Weekly, anchor);

        Assert.Equal(anchor, result);
    }

    [Theory]
    [InlineData(BillFrequency.Weekly, "2026-10-08", "2026-11-10", "2026-11-12")] // +7d steps: 10/8,15,22,29,11/5,12
    [InlineData(BillFrequency.BiWeekly, "2026-10-01", "2026-11-10", "2026-11-12")] // +14d steps: 10/1,15,29,11/12
    [InlineData(BillFrequency.Monthly, "2026-08-15", "2026-11-10", "2026-11-15")] // +1mo steps
    [InlineData(BillFrequency.Quarterly, "2026-01-01", "2026-11-10", "2027-01-01")] // +3mo steps
    [InlineData(BillFrequency.Yearly, "2024-11-10", "2026-11-10", "2026-11-10")] // +1y steps, lands exactly on target
    public void NextOccurrenceOnOrAfter_RollsForwardCorrectlyPerFrequency(
        BillFrequency frequency, string anchorStr, string onOrAfterStr, string expectedStr)
    {
        var anchor = DateOnly.Parse(anchorStr);
        var onOrAfter = DateOnly.Parse(onOrAfterStr);
        var expected = DateOnly.Parse(expectedStr);

        var result = RecurrencePattern.NextOccurrenceOnOrAfter(anchor, frequency, onOrAfter);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void NextOccurrenceOnOrAfter_MonthlyAcrossShortMonth_DoesNotSkipAMonth()
    {
        // Anchor on the 31st; stepping through February (28/29 days) must not jump two months.
        var anchor = new DateOnly(2026, 1, 31);
        var result = RecurrencePattern.NextOccurrenceOnOrAfter(anchor, BillFrequency.Monthly, new DateOnly(2026, 2, 1));

        // DateOnly.AddMonths(1) on Jan 31 clamps to the last valid day of February.
        Assert.Equal(new DateOnly(2026, 2, 28), result);
    }

    [Fact]
    public void OccurrencesInRange_WeeklyBillAcrossAMonth_ReturnsEveryOccurrence()
    {
        // Matches the Week 5 scenario: a $20/week bill anchored 2026-10-08, queried over
        // 2026-10-10..2026-11-10, should hit every 7-day occurrence in that window.
        var anchor = new DateOnly(2026, 10, 8);
        var start = new DateOnly(2026, 10, 10);
        var end = new DateOnly(2026, 11, 10);

        var occurrences = RecurrencePattern.OccurrencesInRange(anchor, BillFrequency.Weekly, start, end).ToList();

        Assert.Equal(
            [
                new DateOnly(2026, 10, 15),
                new DateOnly(2026, 10, 22),
                new DateOnly(2026, 10, 29),
                new DateOnly(2026, 11, 5),
            ],
            occurrences);
    }

    [Fact]
    public void OccurrencesInRange_NoOccurrenceInWindow_ReturnsEmpty()
    {
        var anchor = new DateOnly(2027, 1, 1);
        var occurrences = RecurrencePattern.OccurrencesInRange(
            anchor, BillFrequency.Monthly, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        Assert.Empty(occurrences);
    }

    [Fact]
    public void OccurrencesInRange_RangeBoundariesAreInclusive()
    {
        var anchor = new DateOnly(2026, 11, 1);
        var occurrences = RecurrencePattern.OccurrencesInRange(
            anchor, BillFrequency.Monthly, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 1)).ToList();

        Assert.Single(occurrences);
        Assert.Equal(anchor, occurrences[0]);
    }
}
