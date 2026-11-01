using BudgetPlanner.Data;
using BudgetPlanner.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Services;

public record UpcomingBill(RecurringBill Bill, DateOnly NextDueDate);

public class RecurringBillService(IDbContextFactory<ApplicationDbContext> dbFactory)
{
    public async Task<List<RecurringBill>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.RecurringBills.Where(b => b.UserId == userId).OrderBy(b => b.DueDate).ToListAsync(ct);
    }

    public async Task AddAsync(RecurringBill bill, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.RecurringBills.Add(bill);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> UpdateAsync(int userId, RecurringBill updated, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.RecurringBills.FirstOrDefaultAsync(b => b.UserId == userId && b.Id == updated.Id, ct);
        if (existing is null)
        {
            return false;
        }

        existing.Name = updated.Name;
        existing.Amount = updated.Amount;
        existing.Frequency = updated.Frequency;
        existing.DueDate = updated.DueDate;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.RecurringBills.FirstOrDefaultAsync(b => b.UserId == userId && b.Id == id, ct);
        if (existing is not null)
        {
            db.RecurringBills.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    // FR-09: bills whose next occurrence falls within `withinDays` of `asOf`, soonest first.
    public async Task<List<UpcomingBill>> GetUpcomingAsync(int userId, DateOnly asOf, int withinDays, CancellationToken ct = default)
    {
        var bills = await GetForUserAsync(userId, ct);
        var cutoff = asOf.AddDays(withinDays);

        return bills
            .Select(b => new UpcomingBill(b, RecurrencePattern.NextOccurrenceOnOrAfter(b.DueDate, b.Frequency, asOf)))
            .Where(u => u.NextDueDate <= cutoff)
            .OrderBy(u => u.NextDueDate)
            .ToList();
    }

    // FR-10: total recurring-bill obligation over a period - every occurrence of every bill that
    // falls within [start, end], not just one per bill. This is the figure the Week 8 planning
    // engine will add to required expenses before allocating the rest of the budget.
    public async Task<decimal> GetTotalDueInPeriodAsync(int userId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        var bills = await GetForUserAsync(userId, ct);
        return bills.Sum(b => RecurrencePattern.OccurrencesInRange(b.DueDate, b.Frequency, start, end).Count() * b.Amount);
    }
}
