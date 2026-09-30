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

    // FR-07: totals for income over a selected period (inclusive of both endpoints).
    public async Task<decimal> GetTotalAsync(int userId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Incomes
            .Where(i => i.UserId == userId && i.Date >= start && i.Date <= end)
            .SumAsync(i => (decimal?)i.Amount, ct) ?? 0m;
    }
}
