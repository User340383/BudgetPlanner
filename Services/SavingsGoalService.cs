using BudgetPlanner.Data;
using BudgetPlanner.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Services;

public record SavingsGoalStatus(
    SavingsGoal Goal,
    decimal CurrentAmount,
    double ProgressPercent,
    bool IsComplete,
    bool IsOverdue,
    DateOnly? ProjectedCompletionDate);

public class SavingsGoalService(IDbContextFactory<ApplicationDbContext> dbFactory, TimeProvider timeProvider)
{
    public async Task<List<SavingsGoal>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.SavingsGoals
            .Where(g => g.UserId == userId)
            .OrderBy(g => g.Priority)
            .ThenBy(g => g.Deadline)
            .ToListAsync(ct);
    }

    public async Task AddAsync(SavingsGoal goal, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.SavingsGoals.Add(goal);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> UpdateAsync(int userId, SavingsGoal updated, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.SavingsGoals.FirstOrDefaultAsync(g => g.UserId == userId && g.Id == updated.Id, ct);
        if (existing is null)
        {
            return false;
        }

        existing.Name = updated.Name;
        existing.TargetAmount = updated.TargetAmount;
        existing.Deadline = updated.Deadline;
        existing.Priority = updated.Priority;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteAsync(int userId, int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.SavingsGoals.FirstOrDefaultAsync(g => g.UserId == userId && g.Id == id, ct);
        if (existing is not null)
        {
            db.SavingsGoals.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<List<SavingsContribution>> GetContributionsAsync(int userId, int goalId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.SavingsContributions
            .Where(c => c.SavingsGoalId == goalId && c.SavingsGoal!.UserId == userId)
            .OrderByDescending(c => c.Date)
            .ToListAsync(ct);
    }

    // Returns false if the goal doesn't belong to this user.
    public async Task<bool> AddContributionAsync(int userId, int goalId, decimal amount, DateOnly date, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        if (!await db.SavingsGoals.AnyAsync(g => g.Id == goalId && g.UserId == userId, ct))
        {
            return false;
        }

        db.SavingsContributions.Add(new SavingsContribution { SavingsGoalId = goalId, Amount = amount, Date = date });
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteContributionAsync(int userId, int contributionId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.SavingsContributions
            .FirstOrDefaultAsync(c => c.Id == contributionId && c.SavingsGoal!.UserId == userId, ct);
        if (existing is not null)
        {
            db.SavingsContributions.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    // FR-15/FR-16: progress and a projected completion date derived from the contribution
    // history's average daily rate. A goal needs at least one contribution made before today
    // to establish a rate; without that there's nothing to project from.
    public async Task<List<SavingsGoalStatus>> GetStatusesForUserAsync(int userId, CancellationToken ct = default)
    {
        var goals = await GetForUserAsync(userId, ct);

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var statuses = new List<SavingsGoalStatus>(goals.Count);
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

        foreach (var goal in goals)
        {
            var contributions = await db.SavingsContributions
                .Where(c => c.SavingsGoalId == goal.Id)
                .ToListAsync(ct);

            var currentAmount = contributions.Sum(c => c.Amount);
            var isComplete = currentAmount >= goal.TargetAmount;
            var progressPercent = goal.TargetAmount > 0
                ? (double)(currentAmount / goal.TargetAmount * 100)
                : 0;

            DateOnly? projectedCompletion = null;
            if (!isComplete && contributions.Count > 0)
            {
                var earliest = contributions.Min(c => c.Date);
                var elapsedDays = today.DayNumber - earliest.DayNumber;
                if (elapsedDays > 0)
                {
                    var dailyRate = currentAmount / elapsedDays;
                    if (dailyRate > 0)
                    {
                        var remaining = goal.TargetAmount - currentAmount;
                        var daysNeeded = (double)(remaining / dailyRate);
                        projectedCompletion = today.AddDays((int)Math.Ceiling(daysNeeded));
                    }
                }
            }

            var isOverdue = !isComplete && today > goal.Deadline;

            statuses.Add(new SavingsGoalStatus(goal, currentAmount, progressPercent, isComplete, isOverdue, projectedCompletion));
        }

        return statuses;
    }
}
