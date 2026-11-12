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
        existing.Frequency = updated.Frequency;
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

    // FR-06/FR-07: totals for expenses over a selected period (inclusive of both endpoints).
    // A one-time entry counts only if its own Date falls in the period; a recurring entry's
    // Date is its anchor occurrence and counts once per occurrence that rolls into the period
    // (same projection as recurring bills and recurring income).
    public async Task<decimal> GetTotalAsync(int userId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var expenses = await db.Expenses.Where(e => e.UserId == userId).ToListAsync(ct);
        return expenses.Sum(e => AmountInRange(e, start, end));
    }

    // FR-18: the planning engine needs essential expenses isolated from discretionary ones to
    // treat them as a required obligation, the same way recurring bills are.
    public async Task<decimal> GetTotalAsync(int userId, DateOnly start, DateOnly end, bool isEssential, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var expenses = await db.Expenses.Where(e => e.UserId == userId && e.IsEssential == isEssential).ToListAsync(ct);
        return expenses.Sum(e => AmountInRange(e, start, end));
    }

    private static decimal AmountInRange(Expense expense, DateOnly start, DateOnly end)
    {
        if (expense.IsRecurring && expense.Frequency is BillFrequency frequency)
        {
            return RecurrencePattern.OccurrencesInRange(expense.Date, frequency, start, end).Count() * expense.Amount;
        }

        return expense.Date >= start && expense.Date <= end ? expense.Amount : 0m;
    }

    // Actual spending for a single category over a period, recurrence-aware - what BudgetService
    // uses to compare against a category's limit. A raw "Date between start and end" query here
    // would silently miss a recurring expense anchored outside the period but due inside it.
    public async Task<decimal> GetTotalForCategoryAsync(
        int userId, int categoryId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var expenses = await db.Expenses.Where(e => e.UserId == userId && e.CategoryId == categoryId).ToListAsync(ct);
        return expenses.Sum(e => AmountInRange(e, start, end));
    }

    // FR-25: spending broken down by category for the dashboard's "Spending by category" chart,
    // highest first. Categories with nothing spent in the period are left out rather than shown
    // as zero-width bars.
    public async Task<List<(string CategoryName, decimal Total)>> GetTotalsByCategoryAsync(
        int userId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var expenses = await db.Expenses
            .Where(e => e.UserId == userId)
            .Include(e => e.Category)
            .ToListAsync(ct);

        return expenses
            .GroupBy(e => e.Category?.Name ?? "Uncategorized")
            .Select(g => (CategoryName: g.Key, Total: g.Sum(e => AmountInRange(e, start, end))))
            .Where(x => x.Total > 0)
            .OrderByDescending(x => x.Total)
            .ToList();
    }
}
