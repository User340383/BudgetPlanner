using BudgetPlanner.Data;
using BudgetPlanner.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Services;

// FR-21: hypothetical what-if scenarios, stored separately from real financial data so creating
// or editing one never touches an actual Income/Expense/Budget/etc. record.
public class FinancialScenarioService(IDbContextFactory<ApplicationDbContext> dbFactory)
{
    public async Task<List<FinancialScenario>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.FinancialScenarios
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task AddAsync(FinancialScenario scenario, CancellationToken ct = default)
    {
        scenario.CreatedAt = DateTime.UtcNow;
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.FinancialScenarios.Add(scenario);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> UpdateAsync(int userId, FinancialScenario updated, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.FinancialScenarios.FirstOrDefaultAsync(s => s.UserId == userId && s.Id == updated.Id, ct);
        if (existing is null)
        {
            return false;
        }

        existing.Name = updated.Name;
        existing.Description = updated.Description;
        existing.IncomeAdjustment = updated.IncomeAdjustment;
        existing.ExpenseAdjustment = updated.ExpenseAdjustment;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.FinancialScenarios.FirstOrDefaultAsync(s => s.UserId == userId && s.Id == id, ct);
        if (existing is not null)
        {
            db.FinancialScenarios.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }
}
