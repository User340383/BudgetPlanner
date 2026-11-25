using BudgetPlanner.Models;

namespace BudgetPlanner.Services;

// Week 13 (Finalization & Presentation): "prepare demonstration data" - a one-click way to
// populate a realistic, varied financial scenario for the current user so the app can be
// demoed without manually typing in a dozen records first. Additive only (never deletes
// existing data) and goes through every existing service's own AddAsync, the same path a real
// user's form submission takes, so seeded data is validated and scoped exactly like anything
// entered by hand.
public class DemoDataSeederService(
    CategoryService categoryService,
    IncomeService incomeService,
    ExpenseService expenseService,
    RecurringBillService billService,
    BudgetService budgetService,
    SavingsGoalService savingsGoalService,
    FinancialScenarioService scenarioService,
    TimeProvider timeProvider)
{
    public async Task SeedForUserAsync(int userId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

        var categories = await categoryService.GetForUserAsync(userId, ct);
        if (categories.Count == 0)
        {
            await categoryService.SeedDefaultsAsync(userId, ct);
            categories = await categoryService.GetForUserAsync(userId, ct);
        }

        int CategoryId(string name) => categories.First(c => c.Name == name).Id;

        // Income: a recurring paycheck with enough history to project forward and back,
        // plus a one-time windfall for variety.
        await incomeService.AddAsync(new Income
        {
            UserId = userId,
            Amount = 2200m,
            Date = today.AddDays(-56),
            IsRecurring = true,
            Frequency = BillFrequency.BiWeekly,
            Description = "Paycheck",
        }, ct);
        await incomeService.AddAsync(new Income
        {
            UserId = userId,
            Amount = 450m,
            Date = today.AddDays(-28),
            Description = "Tax refund",
        }, ct);

        // Essential recurring expenses (required obligations for the Planning Engine).
        await expenseService.AddAsync(userId, new Expense
        {
            Amount = 450m,
            Date = today.AddDays(-10),
            CategoryId = CategoryId("Groceries"),
            IsRecurring = true,
            Frequency = BillFrequency.Monthly,
            IsEssential = true,
            Description = "Groceries",
        }, ct);
        await expenseService.AddAsync(userId, new Expense
        {
            Amount = 160m,
            Date = today.AddDays(-12),
            CategoryId = CategoryId("Utilities"),
            IsRecurring = true,
            Frequency = BillFrequency.Monthly,
            IsEssential = true,
            Description = "Electric & water",
        }, ct);
        await expenseService.AddAsync(userId, new Expense
        {
            Amount = 120m,
            Date = today.AddDays(-40),
            CategoryId = CategoryId("Housing"),
            IsEssential = true,
            Description = "Minor home repair",
        }, ct);

        // Discretionary one-time expenses - several categories, recent dates, so the
        // dashboard's "Spending by Category" chart and the current month's budgets both have
        // something interesting to show.
        await expenseService.AddAsync(userId, new Expense { Amount = 65m, Date = today.AddDays(-8), CategoryId = CategoryId("Entertainment"), Description = "Concert tickets" }, ct);
        await expenseService.AddAsync(userId, new Expense { Amount = 18m, Date = today.AddDays(-2), CategoryId = CategoryId("Entertainment"), Description = "Streaming subscription" }, ct);
        await expenseService.AddAsync(userId, new Expense { Amount = 45m, Date = today.AddDays(-6), CategoryId = CategoryId("Transportation"), Description = "Gas" }, ct);
        await expenseService.AddAsync(userId, new Expense { Amount = 22m, Date = today.AddDays(-1), CategoryId = CategoryId("Transportation"), Description = "Rideshare" }, ct);
        await expenseService.AddAsync(userId, new Expense { Amount = 75m, Date = today.AddDays(-35), CategoryId = CategoryId("Other"), Description = "Gift" }, ct);

        // Recurring bills - no category, these are the fixed obligations the Bills page tracks.
        // Two anchored within the dashboard's default 14-day "upcoming" window and two outside
        // it, so that widget has something to show immediately and still demonstrates its
        // adjustable window when widened.
        await billService.AddAsync(new RecurringBill { UserId = userId, Name = "Rent", Amount = 1400m, Frequency = BillFrequency.Monthly, DueDate = today.AddDays(5) }, ct);
        await billService.AddAsync(new RecurringBill { UserId = userId, Name = "Internet", Amount = 60m, Frequency = BillFrequency.Monthly, DueDate = today.AddDays(9) }, ct);
        await billService.AddAsync(new RecurringBill { UserId = userId, Name = "Phone", Amount = 45m, Frequency = BillFrequency.Monthly, DueDate = today.AddDays(-5) }, ct);
        await billService.AddAsync(new RecurringBill { UserId = userId, Name = "Car Insurance", Amount = 130m, Frequency = BillFrequency.Quarterly, DueDate = today.AddDays(20) }, ct);

        // Budgets for the current month - deliberately a mix of comfortably under, close to,
        // and over the limit, so the status badges on the Budgets page and dashboard meters
        // show every state rather than all-good or all-bad.
        var periodStart = new DateOnly(today.Year, today.Month, 1);
        var periodEnd = new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        await budgetService.AddAsync(userId, new Budget { CategoryId = CategoryId("Groceries"), LimitAmount = 500m, PeriodStart = periodStart, PeriodEnd = periodEnd }, ct);
        await budgetService.AddAsync(userId, new Budget { CategoryId = CategoryId("Entertainment"), LimitAmount = 100m, PeriodStart = periodStart, PeriodEnd = periodEnd }, ct);
        await budgetService.AddAsync(userId, new Budget { CategoryId = CategoryId("Transportation"), LimitAmount = 50m, PeriodStart = periodStart, PeriodEnd = periodEnd }, ct);

        // Savings goals with enough contribution history to produce a real projected
        // completion date, not just "not enough history yet".
        await savingsGoalService.AddAsync(new SavingsGoal { UserId = userId, Name = "Emergency Fund", TargetAmount = 10000m, Deadline = today.AddDays(365), Priority = 1 }, ct);
        await savingsGoalService.AddAsync(new SavingsGoal { UserId = userId, Name = "Vacation", TargetAmount = 3000m, Deadline = today.AddDays(180), Priority = 2 }, ct);

        var goals = await savingsGoalService.GetForUserAsync(userId, ct);
        var emergencyFundId = goals.First(g => g.Name == "Emergency Fund").Id;
        var vacationId = goals.First(g => g.Name == "Vacation").Id;

        await savingsGoalService.AddContributionAsync(userId, emergencyFundId, 500m, today.AddDays(-60), ct);
        await savingsGoalService.AddContributionAsync(userId, emergencyFundId, 500m, today.AddDays(-30), ct);
        await savingsGoalService.AddContributionAsync(userId, emergencyFundId, 500m, today.AddDays(-5), ct);
        await savingsGoalService.AddContributionAsync(userId, vacationId, 300m, today.AddDays(-45), ct);
        await savingsGoalService.AddContributionAsync(userId, vacationId, 300m, today.AddDays(-10), ct);

        // What-if scenarios - one favorable, one unfavorable, so the comparison page has
        // something to contrast against the real plan either way.
        await scenarioService.AddAsync(new FinancialScenario
        {
            UserId = userId,
            Name = "If I get a raise",
            Description = "Modeling a $400/month raise",
            IncomeAdjustment = 400m,
            ExpenseAdjustment = 0m,
        }, ct);
        await scenarioService.AddAsync(new FinancialScenario
        {
            UserId = userId,
            Name = "New car payment",
            Description = "Modeling a new $350/month car payment added as a required expense",
            IncomeAdjustment = 0m,
            ExpenseAdjustment = 350m,
        }, ct);
    }
}
