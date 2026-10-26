using BudgetPlanner.Data;
using BudgetPlanner.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Services;

public class ExpenseService(IDbContextFactory<ApplicationDbContext> dbFactory)
{
    public async Task<List<Expense>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Expenses
            .Where(e => e.UserId == userId)
            .Include(e => e.Category)
            .OrderByDescending(e => e.Date)
            .ToListAsync(ct);
    }

    // Returns false if the category doesn't belong to this user (defense in depth beyond the
    // dropdown only ever listing the user's own categories - NFR-05).
    public async Task<bool> AddAsync(int userId, Expense expense, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        if (!await db.Categories.AnyAsync(c => c.Id == expense.CategoryId && c.UserId == userId, ct))
        {
            return false;
        }

        expense.UserId = userId;
        db.Expenses.Add(expense);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> UpdateAsync(int userId, Expense updated, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Expenses.FirstOrDefaultAsync(e => e.UserId == userId && e.Id == updated.Id, ct);
        if (existing is null || !await db.Categories.AnyAsync(c => c.Id == updated.CategoryId && c.UserId == userId, ct))
        {
            return false;
        }

        existing.Amount = updated.Amount;
        existing.Date = updated.Date;
        existing.CategoryId = updated.CategoryId;
        existing.IsRecurring = updated.IsRecurring;
        existing.IsEssential = updated.IsEssential;
        existing.Description = updated.Description;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Expenses.FirstOrDefaultAsync(e => e.UserId == userId && e.Id == id, ct);
        if (existing is not null)
        {
            db.Expenses.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    // FR-07: totals for expenses over a selected period (inclusive of both endpoints).
    public async Task<decimal> GetTotalAsync(int userId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Expenses
            .Where(e => e.UserId == userId && e.Date >= start && e.Date <= end)
            .SumAsync(e => (decimal?)e.Amount, ct) ?? 0m;
    }

    // FR-18: the planning engine needs essential expenses isolated from discretionary ones to
    // treat them as a required obligation, the same way recurring bills are.
    public async Task<decimal> GetTotalAsync(int userId, DateOnly start, DateOnly end, bool isEssential, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Expenses
            .Where(e => e.UserId == userId && e.Date >= start && e.Date <= end && e.IsEssential == isEssential)
            .SumAsync(e => (decimal?)e.Amount, ct) ?? 0m;
    }
}
