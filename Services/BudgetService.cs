using BudgetPlanner.Data;
using BudgetPlanner.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Services;

public record BudgetStatus(Budget Budget, decimal ActualSpent, bool IsOverBudget, bool IsProjectedToExceed, decimal? ProjectedTotal);

public class BudgetService(IDbContextFactory<ApplicationDbContext> dbFactory, ExpenseService expenseService, TimeProvider timeProvider)
{
    public async Task<List<Budget>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Budgets
            .Where(b => b.UserId == userId)
            .Include(b => b.Category)
            .OrderByDescending(b => b.PeriodStart)
            .ToListAsync(ct);
    }

    // Returns false if the category doesn't belong to this user, or if a budget already exists
    // for that category covering the exact same period (the Week 2 unique index).
    public async Task<bool> AddAsync(int userId, Budget budget, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        if (!await db.Categories.AnyAsync(c => c.Id == budget.CategoryId && c.UserId == userId, ct))
        {
            return false;
        }

        budget.UserId = userId;
        db.Budgets.Add(budget);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    public async Task<bool> UpdateAsync(int userId, Budget updated, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Budgets.FirstOrDefaultAsync(b => b.UserId == userId && b.Id == updated.Id, ct);
        if (existing is null || !await db.Categories.AnyAsync(c => c.Id == updated.CategoryId && c.UserId == userId, ct))
        {
            return false;
        }

        existing.CategoryId = updated.CategoryId;
        existing.LimitAmount = updated.LimitAmount;
        existing.PeriodStart = updated.PeriodStart;
        existing.PeriodEnd = updated.PeriodEnd;
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Budgets.FirstOrDefaultAsync(b => b.UserId == userId && b.Id == id, ct);
        if (existing is not null)
        {
            db.Budgets.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    // FR-12: actual spending (from Expenses in the same category and period, recurring expenses
    // included via the same projection ExpenseService and the Planning Engine use - a raw
    // Date-range query here would silently miss a recurring expense anchored outside the period
    // but due inside it) vs. the limit.
    // FR-13: flags budgets already over, and - for periods currently in progress - budgets on
    // track to exceed their limit by the end of the period based on the spending rate so far.
    public async Task<List<BudgetStatus>> GetStatusesForUserAsync(int userId, CancellationToken ct = default)
    {
        var budgets = await GetForUserAsync(userId, ct);

        var statuses = new List<BudgetStatus>(budgets.Count);
        foreach (var budget in budgets)
        {
            var actual = await expenseService.GetTotalForCategoryAsync(userId, budget.CategoryId, budget.PeriodStart, budget.PeriodEnd, ct);
            statuses.Add(BuildStatus(budget, actual));
        }

        return statuses;
    }

    private BudgetStatus BuildStatus(Budget budget, decimal actual)
    {
        var isOverBudget = actual > budget.LimitAmount;
        decimal? projectedTotal = null;
        var isProjectedToExceed = false;

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        if (!isOverBudget && today >= budget.PeriodStart && today < budget.PeriodEnd)
        {
            var totalDays = budget.PeriodEnd.DayNumber - budget.PeriodStart.DayNumber + 1;
            var elapsedDays = today.DayNumber - budget.PeriodStart.DayNumber + 1;
            if (elapsedDays > 0 && totalDays > 0)
            {
                var projected = actual / elapsedDays * totalDays;
                projectedTotal = projected;
                isProjectedToExceed = projected > budget.LimitAmount;
            }
        }

        return new BudgetStatus(budget, actual, isOverBudget, isProjectedToExceed, projectedTotal);
    }
}
