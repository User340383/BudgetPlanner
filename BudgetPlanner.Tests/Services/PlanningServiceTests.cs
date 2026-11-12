using BudgetPlanner.Models;
using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

// NFR-09 / Week 12: the planning algorithm evaluated against representative financial
// scenarios, as deterministic, fast, repeatable unit tests rather than the one-off manual
// browser scripts used to verify it week to week during development.
public class PlanningServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly DateOnly PeriodStart = new(2026, 11, 1);
    private static readonly DateOnly PeriodEnd = new(2026, 11, 30);

    private sealed record Services(
        PlanningService Planning,
        IncomeService Income,
        ExpenseService Expense,
        RecurringBillService Bill,
        BudgetService Budget,
        SavingsGoalService SavingsGoal,
        CategoryService Category);

    private static Services CreateServices(TestDbContextFactory dbFactory)
    {
        var timeProvider = new FakeTimeProvider(Today);
        var income = new IncomeService(dbFactory);
        var expense = new ExpenseService(dbFactory);
        var bill = new RecurringBillService(dbFactory);
        var budget = new BudgetService(dbFactory, expense, timeProvider);
        var savingsGoal = new SavingsGoalService(dbFactory, timeProvider);
        var category = new CategoryService(dbFactory);
        var planning = new PlanningService(income, expense, bill, budget, savingsGoal);
        return new Services(planning, income, expense, bill, budget, savingsGoal, category);
    }

    // --- Scenario 1: everything comfortable, no obligations at all -> no warnings ---
    [Fact]
    public async Task AmpleIncomeWithNoObligations_ProducesNoWarnings()
    {
        using var dbFactory = new TestDbContextFactory();
        var svc = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await svc.Income.AddAsync(new Income { UserId = userId, Amount = 10000m, Date = PeriodStart });

        var plan = await svc.Planning.GeneratePlanAsync(userId, PeriodStart, PeriodEnd);

        Assert.Empty(plan.Warnings);
        Assert.False(plan.HasIncomeShortfall);
        Assert.Equal(10000m, plan.AvailableIncome);
    }

    // --- Scenario 2: the full Week 8 shortfall scenario, covering FR-17 through FR-19 in one
    // internally-consistent pass: required obligations, priority-ordered savings allocation with
    // a genuine shortfall, and budget scaling, all stemming from one income figure. ---
    public class FullShortfallScenario
    {
        private readonly TestDbContextFactory dbFactory = new();
        private readonly Services svc;
        private readonly int userId;
        private FinancialPlan plan = null!;

        public FullShortfallScenario()
        {
            svc = CreateServices(dbFactory);
            userId = TestData.CreateUserAsync(dbFactory).GetAwaiter().GetResult();
        }

        private async Task SeedAndGenerateAsync()
        {
            // Income $3,000; required = $1,000 bill + $200 essential expense = $1,200.
            // Remaining after required = $1,800. A $50 non-essential expense must NOT count.
            await svc.Income.AddAsync(new Income { UserId = userId, Amount = 3000m, Date = PeriodStart });
            await svc.Bill.AddAsync(new RecurringBill { UserId = userId, Name = "Rent", Amount = 1000m, Frequency = BillFrequency.Monthly, DueDate = PeriodStart });
            var housingCategory = await TestData.CreateCategoryAsync(dbFactory, userId, "Insurance");
            await svc.Expense.AddAsync(userId, new Expense { Amount = 200m, Date = PeriodStart.AddDays(4), CategoryId = housingCategory, IsEssential = true });
            var entertainmentCategory = await TestData.CreateCategoryAsync(dbFactory, userId, "Entertainment");
            await svc.Expense.AddAsync(userId, new Expense { Amount = 50m, Date = PeriodStart.AddDays(9), CategoryId = entertainmentCategory, IsEssential = false });

            // Vacation Fund (priority 1) needs $666.67/mo; New Car (priority 2) needs $20,000/mo -
            // combined need ($20,666.67) is far beyond the $1,800 available (conflicting goals).
            await svc.SavingsGoal.AddAsync(new SavingsGoal { UserId = userId, Name = "Vacation Fund", TargetAmount = 5000m, Deadline = new DateOnly(2027, 5, 1), Priority = 1 });
            var vacationGoal = (await svc.SavingsGoal.GetForUserAsync(userId)).Single(g => g.Name == "Vacation Fund");
            await svc.SavingsGoal.AddContributionAsync(userId, vacationGoal.Id, 1000m, new DateOnly(2026, 10, 1));
            await svc.SavingsGoal.AddAsync(new SavingsGoal { UserId = userId, Name = "New Car", TargetAmount = 20000m, Deadline = new DateOnly(2026, 12, 1), Priority = 2 });

            // Groceries budget: by the time savings takes everything, nothing is left for it.
            var groceriesCategory = await TestData.CreateCategoryAsync(dbFactory, userId, "Groceries");
            await svc.Budget.AddAsync(userId, new Budget { CategoryId = groceriesCategory, LimitAmount = 400m, PeriodStart = PeriodStart, PeriodEnd = PeriodEnd });

            plan = await svc.Planning.GeneratePlanAsync(userId, PeriodStart, PeriodEnd);
        }

        [Fact]
        public async Task NonEssentialExpenseIsExcludedFromRequired()
        {
            await SeedAndGenerateAsync();
            Assert.Equal(1200m, plan.TotalRequiredExpenses);
            Assert.Equal(1800m, plan.RemainingAfterRequired);
            Assert.False(plan.HasIncomeShortfall);
        }

        [Fact]
        public async Task HigherPrioritySavingsGoalIsFullyFundedFirst()
        {
            await SeedAndGenerateAsync();
            var vacation = plan.SavingsAllocations.Single(a => a.Goal.Name == "Vacation Fund");
            Assert.Equal(666.67m, vacation.RecommendedContribution, 2);
            Assert.False(vacation.IsShortfall);
        }

        [Fact]
        public async Task LowerPrioritySavingsGoalOnlyGetsTheLeftover()
        {
            await SeedAndGenerateAsync();
            var newCar = plan.SavingsAllocations.Single(a => a.Goal.Name == "New Car");
            Assert.Equal(1133.33m, newCar.RecommendedContribution, 2);
            Assert.True(newCar.IsShortfall);
            Assert.Equal(1800m, plan.TotalSavingsAllocated);
        }

        [Fact]
        public async Task ConflictingGoalsWarningNamesTheCombinedShortfall()
        {
            await SeedAndGenerateAsync();
            Assert.Contains(plan.Warnings, w => w.Contains("competing for limited funds") && w.Contains("20,666.67"));
        }

        [Fact]
        public async Task BudgetWithNoFundsLeftIsScaledToZeroAndFlagged()
        {
            await SeedAndGenerateAsync();
            var groceries = plan.BudgetAllocations.Single();
            Assert.Equal(0m, groceries.RecommendedAmount);
            Assert.True(groceries.IsShortfall);
            Assert.Contains(plan.Warnings, w => w.Contains("0%"));
        }
    }

    // --- Scenario 3 (Week 9): manual overrides recompute downstream totals without mislabeling
    // untouched allocations, and a deliberate over-allocation is flagged. ---
    [Fact]
    public async Task ManualOverride_OnOneGoal_DoesNotAffectAnUntouchedGoalsShortfallFlag()
    {
        using var dbFactory = new TestDbContextFactory();
        var svc = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await svc.Income.AddAsync(new Income { UserId = userId, Amount = 1800m, Date = PeriodStart });
        await svc.SavingsGoal.AddAsync(new SavingsGoal { UserId = userId, Name = "A", TargetAmount = 5000m, Deadline = new DateOnly(2027, 5, 1), Priority = 1 });
        await svc.SavingsGoal.AddAsync(new SavingsGoal { UserId = userId, Name = "B", TargetAmount = 20000m, Deadline = new DateOnly(2026, 12, 1), Priority = 2 });
        var goalA = (await svc.SavingsGoal.GetForUserAsync(userId)).Single(g => g.Name == "A");
        var goalB = (await svc.SavingsGoal.GetForUserAsync(userId)).Single(g => g.Name == "B");

        var overridden = await svc.Planning.GeneratePlanAsync(
            userId, PeriodStart, PeriodEnd,
            savingsOverrides: new Dictionary<int, decimal> { [goalB.Id] = 0m });

        var allocationA = overridden.SavingsAllocations.Single(a => a.Goal.Id == goalA.Id);
        var allocationB = overridden.SavingsAllocations.Single(a => a.Goal.Id == goalB.Id);
        Assert.False(allocationA.IsOverridden);
        Assert.True(allocationB.IsOverridden);
        // A's own need ($5000 / 6 months = $833.33) caps it regardless of how much pool is
        // freed up by B's override - it takes what it needs, not everything left over.
        Assert.Equal(833.33m, allocationA.RecommendedContribution, 2);
        Assert.False(allocationA.IsShortfall);
    }

    [Fact]
    public async Task ManualOverride_ExceedingAvailableFunds_IsFlaggedWithASpecificWarning()
    {
        using var dbFactory = new TestDbContextFactory();
        var svc = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await svc.Income.AddAsync(new Income { UserId = userId, Amount = 1000m, Date = PeriodStart });
        await svc.SavingsGoal.AddAsync(new SavingsGoal { UserId = userId, Name = "A", TargetAmount = 500m, Deadline = new DateOnly(2027, 5, 1), Priority = 1 });
        var goalA = (await svc.SavingsGoal.GetForUserAsync(userId)).Single();

        var plan = await svc.Planning.GeneratePlanAsync(
            userId, PeriodStart, PeriodEnd,
            savingsOverrides: new Dictionary<int, decimal> { [goalA.Id] = 99999m });

        Assert.Contains(plan.Warnings, w => w.Contains("Your adjusted savings allocations total"));
    }

    // --- Scenario 4 (Week 10): what-if adjustments perturb the same engine's inputs without
    // touching real data, and produce independent results from the real plan. ---
    [Fact]
    public async Task WhatIfIncomeAdjustment_ChangesThePlanWithoutTouchingRealIncomeTotal()
    {
        using var dbFactory = new TestDbContextFactory();
        var svc = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await svc.Income.AddAsync(new Income { UserId = userId, Amount = 2000m, Date = PeriodStart });
        await svc.Bill.AddAsync(new RecurringBill { UserId = userId, Name = "Rent", Amount = 1800m, Frequency = BillFrequency.Monthly, DueDate = PeriodStart });

        var realPlan = await svc.Planning.GeneratePlanAsync(userId, PeriodStart, PeriodEnd);
        var raiseScenarioPlan = await svc.Planning.GeneratePlanAsync(userId, PeriodStart, PeriodEnd, incomeAdjustment: 500m);

        Assert.Equal(2000m, realPlan.AvailableIncome);
        Assert.Equal(200m, realPlan.RemainingAfterRequired);
        Assert.Equal(2500m, raiseScenarioPlan.AvailableIncome);
        Assert.Equal(700m, raiseScenarioPlan.RemainingAfterRequired);

        // The real stored income total is unaffected by having generated a what-if plan.
        var realIncomeTotal = await svc.Income.GetTotalAsync(userId, PeriodStart, PeriodEnd);
        Assert.Equal(2000m, realIncomeTotal);
    }

    [Fact]
    public async Task WhatIfExpenseAdjustment_CanIntroduceAShortfallTheRealPlanDoesNotHave()
    {
        using var dbFactory = new TestDbContextFactory();
        var svc = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await svc.Income.AddAsync(new Income { UserId = userId, Amount = 2000m, Date = PeriodStart });
        await svc.Bill.AddAsync(new RecurringBill { UserId = userId, Name = "Rent", Amount = 1800m, Frequency = BillFrequency.Monthly, DueDate = PeriodStart });

        var realPlan = await svc.Planning.GeneratePlanAsync(userId, PeriodStart, PeriodEnd);
        var newExpenseScenarioPlan = await svc.Planning.GeneratePlanAsync(userId, PeriodStart, PeriodEnd, expenseAdjustment: 500m);

        Assert.False(realPlan.HasIncomeShortfall);
        Assert.True(newExpenseScenarioPlan.HasIncomeShortfall);
        Assert.Equal(-300m, newExpenseScenarioPlan.RemainingAfterRequired);
    }
}
