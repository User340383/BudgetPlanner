using BudgetPlanner.Models;

namespace BudgetPlanner.Services;

// Shared date-rolling math for anything anchored to a date and a BillFrequency - recurring
// bills, and (since Week 9) recurring income and recurring expenses. Kept in one place so all
// three agree on what "next occurrence" and "every occurrence in a range" mean.
public static class RecurrencePattern
{
    public static DateOnly NextOccurrenceOnOrAfter(DateOnly anchor, BillFrequency frequency, DateOnly onOrAfter)
    {
        var next = anchor;
        while (next < onOrAfter)
        {
            next = Advance(next, frequency);
        }

        return next;
    }

    public static IEnumerable<DateOnly> OccurrencesInRange(DateOnly anchor, BillFrequency frequency, DateOnly start, DateOnly end)
    {
        var date = NextOccurrenceOnOrAfter(anchor, frequency, start);
        while (date <= end)
        {
            yield return date;
            date = Advance(date, frequency);
        }
    }

    private static DateOnly Advance(DateOnly date, BillFrequency frequency) => frequency switch
    {
        BillFrequency.Weekly => date.AddDays(7),
        BillFrequency.BiWeekly => date.AddDays(14),
        BillFrequency.Monthly => date.AddMonths(1),
        BillFrequency.Quarterly => date.AddMonths(3),
        BillFrequency.Yearly => date.AddYears(1),
        _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, null)
    };
}
