using BudgetPlanner.Data;
using BudgetPlanner.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Services;

public class IncomeService(IDbContextFactory<ApplicationDbContext> dbFactory)
{
    public async Task<List<Income>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Incomes.Where(i => i.UserId == userId).OrderByDescending(i => i.Date).ToListAsync(ct);
    }

    public async Task AddAsync(Income income, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.Incomes.Add(income);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> UpdateAsync(int userId, Income updated, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Incomes.FirstOrDefaultAsync(i => i.UserId == userId && i.Id == updated.Id, ct);
        if (existing is null)
        {
            return false;
        }

        existing.Amount = updated.Amount;
        existing.Date = updated.Date;
        existing.IsRecurring = updated.IsRecurring;
        existing.Frequency = updated.Frequency;
        existing.Description = updated.Description;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Incomes.FirstOrDefaultAsync(i => i.UserId == userId && i.Id == id, ct);
        if (existing is not null)
        {
            db.Incomes.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    // FR-06/FR-07: totals for income over a selected period (inclusive of both endpoints).
    // A one-time entry counts only if its own Date falls in the period. A recurring entry's
    // Date is its anchor occurrence - it counts once for every occurrence that rolls into the
    // period, the same projection RecurringBillService already uses for bills, so a recurring
    // paycheck logged once keeps showing up in future periods without being re-entered.
    public async Task<decimal> GetTotalAsync(int userId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var incomes = await db.Incomes.Where(i => i.UserId == userId).ToListAsync(ct);

        return incomes.Sum(income =>
        {
            if (income.IsRecurring && income.Frequency is BillFrequency frequency)
            {
                return RecurrencePattern.OccurrencesInRange(income.Date, frequency, start, end).Count() * income.Amount;
            }

            return income.Date >= start && income.Date <= end ? income.Amount : 0m;
        });
    }
}
