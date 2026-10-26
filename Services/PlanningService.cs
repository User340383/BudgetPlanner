namespace BudgetPlanner.Services;

using BudgetPlanner.Models;

public record SavingsAllocation(SavingsGoal Goal, decimal NeededForOnTime, decimal RecommendedContribution, bool IsShortfall);

public record BudgetAllocation(Budget Budget, decimal RecommendedAmount, bool IsShortfall);

public record FinancialPlan(
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    decimal AvailableIncome,
    decimal RequiredBills,
    decimal RequiredEssentialExpenses,
    decimal TotalRequiredExpenses,
    decimal RemainingAfterRequired,
    bool HasIncomeShortfall,
    List<SavingsAllocation> SavingsAllocations,
    decimal TotalSavingsAllocated,
    decimal RemainingAfterSavings,
    List<BudgetAllocation> BudgetAllocations,
    decimal TotalBudgetAllocated,
    decimal UnallocatedDiscretionary,
    List<string> Warnings);

// FR-17 through FR-20: generates a recommended monthly plan from the user's stored financial
// data (income, bills, essential expenses, budgets, savings goals) without persisting
// anything - the spec's Data Design section is explicit that planning results are generated on
// demand rather than stored as permanent records, so this is a pure read/compute service.
// Re-running GeneratePlanAsync after the user edits any of that data (FR-20) naturally produces
// an up-to-date plan, since nothing here is cached.
public class PlanningService(
    IncomeService incomeService,
    ExpenseService expenseService,
    RecurringBillService billService,
    BudgetService budgetService,
    SavingsGoalService savingsGoalService)
{
    public async Task<FinancialPlan> GeneratePlanAsync(int userId, DateOnly periodStart, DateOnly periodEnd, CancellationToken ct = default)
    {
        var warnings = new List<string>();

        // Step 1: available income for the period (FR-17).
        var availableIncome = await incomeService.GetTotalAsync(userId, periodStart, periodEnd, ct);

        // Step 2: required obligations - recurring bills plus expenses already marked essential
        // (FR-18: required obligations are prioritized ahead of discretionary spending).
        var requiredBills = await billService.GetTotalDueInPeriodAsync(userId, periodStart, periodEnd, ct);
        var requiredEssentialExpenses = await expenseService.GetTotalAsync(userId, periodStart, periodEnd, isEssential: true, ct);
        var totalRequired = requiredBills + requiredEssentialExpenses;

        // Step 3: what's left after required obligations.
        var remainingAfterRequired = availableIncome - totalRequired;
        var hasIncomeShortfall = remainingAfterRequired < 0;
        if (hasIncomeShortfall)
        {
            warnings.Add(
                $"Available income ({availableIncome:C}) does not cover required bills and essential " +
                $"expenses ({totalRequired:C}) - shortfall of {-remainingAfterRequired:C}.");
        }

        // Step 4: allocate what's left toward savings goals, highest priority (lowest Priority
        // number) first. Each goal's "need" is the monthly contribution required to reach its
        // target by its deadline; a goal that can't get its full need is flagged (FR-19).
        var goalStatuses = await savingsGoalService.GetStatusesForUserAsync(userId, ct);
        var activeGoals = goalStatuses
            .Where(s => !s.IsComplete)
            .OrderBy(s => s.Goal.Priority)
            .ThenBy(s => s.Goal.Deadline)
            .ToList();

        var fundsForSavings = Math.Max(0, remainingAfterRequired);
        var savingsAllocations = new List<SavingsAllocation>();
        foreach (var status in activeGoals)
        {
            var monthsRemaining = Math.Max(1,
                (status.Goal.Deadline.Year - periodStart.Year) * 12 + (status.Goal.Deadline.Month - periodStart.Month));
            var needed = Math.Max(0m, (status.Goal.TargetAmount - status.CurrentAmount) / monthsRemaining);

            var allocated = Math.Min(needed, fundsForSavings);
            fundsForSavings -= allocated;

            var isShortfall = allocated < needed;
            if (isShortfall)
            {
                warnings.Add(
                    $"\"{status.Goal.Name}\" needs {needed:C} this period to stay on track for its " +
                    $"deadline, but only {allocated:C} could be allocated.");
            }

            savingsAllocations.Add(new SavingsAllocation(status.Goal, needed, allocated, isShortfall));
        }

        var totalSavingsAllocated = savingsAllocations.Sum(a => a.RecommendedContribution);
        var remainingAfterSavings = remainingAfterRequired - totalSavingsAllocated;

        // Step 5: allocate whatever's left to discretionary budget categories, trying to stay
        // within each one's limit. If funds don't cover every limit, scale all of them down
        // proportionally rather than fully funding some and zeroing others.
        var budgets = await budgetService.GetForUserAsync(userId, ct);
        var overlappingBudgets = budgets
            .Where(b => b.PeriodStart <= periodEnd && b.PeriodEnd >= periodStart)
            .ToList();

        var fundsForBudgets = Math.Max(0, remainingAfterSavings);
        var totalLimits = overlappingBudgets.Sum(b => b.LimitAmount);
        var budgetAllocations = new List<BudgetAllocation>();

        if (totalLimits > 0)
        {
            var scale = fundsForBudgets >= totalLimits ? 1m : fundsForBudgets / totalLimits;
            foreach (var budget in overlappingBudgets)
            {
                var recommended = Math.Round(budget.LimitAmount * scale, 2);
                budgetAllocations.Add(new BudgetAllocation(budget, recommended, scale < 1m));
            }

            if (scale < 1m)
            {
                warnings.Add(
                    $"Remaining funds ({fundsForBudgets:C}) cover only {scale:P0} of your budgeted " +
                    $"category limits ({totalLimits:C}) for this period.");
            }
        }

        var totalBudgetAllocated = budgetAllocations.Sum(a => a.RecommendedAmount);
        var unallocatedDiscretionary = Math.Max(0, fundsForBudgets - totalBudgetAllocated);

        // Step 6/7: the warnings list above already captures every unresolved constraint found
        // along the way; the return value is the generated plan itself.
        return new FinancialPlan(
            periodStart,
            periodEnd,
            availableIncome,
            requiredBills,
            requiredEssentialExpenses,
            totalRequired,
            remainingAfterRequired,
            hasIncomeShortfall,
            savingsAllocations,
            totalSavingsAllocated,
            remainingAfterSavings,
            budgetAllocations,
            totalBudgetAllocated,
            unallocatedDiscretionary,
            warnings);
    }
}
