using BudgetPlanner.Models;
using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

public class BudgetServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    private static (BudgetService Budgets, ExpenseService Expenses) CreateServices(TestDbContextFactory dbFactory)
    {
        var expenseService = new ExpenseService(dbFactory);
        var budgetService = new BudgetService(dbFactory, expenseService, new FakeTimeProvider(Today));
        return (budgetService, expenseService);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_SpendingPastTheLimit_IsFlaggedOverBudget()
    {
        using var dbFactory = new TestDbContextFactory();
        var (budgetService, expenseService) = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Housing");

        await expenseService.AddAsync(userId, new Expense { Amount = 80m, Date = new DateOnly(2026, 11, 5), CategoryId = categoryId });
        await budgetService.AddAsync(userId, new Budget { CategoryId = categoryId, LimitAmount = 50m, PeriodStart = new DateOnly(2026, 11, 1), PeriodEnd = new DateOnly(2026, 11, 30) });

        var status = (await budgetService.GetStatusesForUserAsync(userId)).Single();

        Assert.Equal(80m, status.ActualSpent);
        Assert.True(status.IsOverBudget);
        Assert.False(status.IsProjectedToExceed);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_RunRateProjectsPastTheLimit_IsFlaggedProjectedToExceed()
    {
        // 10 of 30 days into November; $150 spent so far against a $300 limit is comfortably
        // under budget today, but the run-rate (150/10*30 = 450) projects past the limit.
        using var dbFactory = new TestDbContextFactory();
        var (budgetService, expenseService) = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Entertainment");

        await expenseService.AddAsync(userId, new Expense { Amount = 150m, Date = new DateOnly(2026, 11, 3), CategoryId = categoryId });
        await budgetService.AddAsync(userId, new Budget { CategoryId = categoryId, LimitAmount = 300m, PeriodStart = new DateOnly(2026, 11, 1), PeriodEnd = new DateOnly(2026, 11, 30) });

        var status = (await budgetService.GetStatusesForUserAsync(userId)).Single();

        Assert.False(status.IsOverBudget);
        Assert.True(status.IsProjectedToExceed);
        Assert.Equal(450m, status.ProjectedTotal);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_WellUnderTheRunRate_IsOnTrack()
    {
        using var dbFactory = new TestDbContextFactory();
        var (budgetService, expenseService) = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Groceries");

        await expenseService.AddAsync(userId, new Expense { Amount = 50m, Date = new DateOnly(2026, 11, 2), CategoryId = categoryId });
        await budgetService.AddAsync(userId, new Budget { CategoryId = categoryId, LimitAmount = 1000m, PeriodStart = new DateOnly(2026, 11, 1), PeriodEnd = new DateOnly(2026, 11, 30) });

        var status = (await budgetService.GetStatusesForUserAsync(userId)).Single();

        Assert.False(status.IsOverBudget);
        Assert.False(status.IsProjectedToExceed);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_CompletedPeriodUnderLimit_DoesNotShowAStaleProjection()
    {
        using var dbFactory = new TestDbContextFactory();
        var (budgetService, expenseService) = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Utilities");

        await expenseService.AddAsync(userId, new Expense { Amount = 50m, Date = new DateOnly(2026, 9, 10), CategoryId = categoryId });
        await budgetService.AddAsync(userId, new Budget { CategoryId = categoryId, LimitAmount = 200m, PeriodStart = new DateOnly(2026, 9, 1), PeriodEnd = new DateOnly(2026, 9, 30) });

        var status = (await budgetService.GetStatusesForUserAsync(userId)).Single();

        Assert.False(status.IsOverBudget);
        Assert.False(status.IsProjectedToExceed);
        Assert.Null(status.ProjectedTotal);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_RecurringExpenseAnchoredBeforeThePeriod_StillCountsTowardActualSpent()
    {
        // Regression test: GetStatusesForUserAsync used to query Expense.Date directly, which
        // silently ignored a recurring expense anchored outside the budget's period but with a
        // projected occurrence inside it. It now goes through ExpenseService's recurrence-aware
        // total, the same as the Planning Engine does.
        using var dbFactory = new TestDbContextFactory();
        var (budgetService, expenseService) = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Housing");

        await expenseService.AddAsync(userId, new Expense
        {
            Amount = 800m,
            Date = new DateOnly(2026, 8, 1), // anchored 3 months before the budget's period
            CategoryId = categoryId,
            IsRecurring = true,
            Frequency = BillFrequency.Monthly,
        });
        await budgetService.AddAsync(userId, new Budget { CategoryId = categoryId, LimitAmount = 1000m, PeriodStart = new DateOnly(2026, 11, 1), PeriodEnd = new DateOnly(2026, 11, 30) });

        var status = (await budgetService.GetStatusesForUserAsync(userId)).Single();

        Assert.Equal(800m, status.ActualSpent);
    }

    [Fact]
    public async Task AddAsync_DuplicatePeriodForSameCategory_IsRejected()
    {
        using var dbFactory = new TestDbContextFactory();
        var (budgetService, _) = CreateServices(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Housing");
        var period = (Start: new DateOnly(2026, 11, 1), End: new DateOnly(2026, 11, 30));

        var first = await budgetService.AddAsync(userId, new Budget { CategoryId = categoryId, LimitAmount = 500m, PeriodStart = period.Start, PeriodEnd = period.End });
        var second = await budgetService.AddAsync(userId, new Budget { CategoryId = categoryId, LimitAmount = 999m, PeriodStart = period.Start, PeriodEnd = period.End });

        Assert.True(first);
        Assert.False(second);
    }

    [Fact]
    public async Task AddAsync_CategoryBelongingToAnotherUser_IsRejected()
    {
        using var dbFactory = new TestDbContextFactory();
        var (budgetService, _) = CreateServices(dbFactory);
        var userA = await TestData.CreateUserAsync(dbFactory);
        var userB = await TestData.CreateUserAsync(dbFactory);
        var categoryBelongingToUserB = await TestData.CreateCategoryAsync(dbFactory, userB, "Housing");

        var result = await budgetService.AddAsync(userA, new Budget
        {
            CategoryId = categoryBelongingToUserB,
            LimitAmount = 500m,
            PeriodStart = new DateOnly(2026, 11, 1),
            PeriodEnd = new DateOnly(2026, 11, 30),
        });

        Assert.False(result);
    }
}
