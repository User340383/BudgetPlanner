using BudgetPlanner.Models;
using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

public class ExpenseServiceTests
{
    [Fact]
    public async Task AddAsync_CategoryBelongingToAnotherUser_IsRejected()
    {
        // NFR-05 defense in depth: even if a request somehow names another user's category id,
        // the service must not accept it.
        using var dbFactory = new TestDbContextFactory();
        var expenseService = new ExpenseService(dbFactory);
        var userA = await TestData.CreateUserAsync(dbFactory);
        var userB = await TestData.CreateUserAsync(dbFactory);
        var categoryBelongingToUserB = await TestData.CreateCategoryAsync(dbFactory, userB, "Housing");

        var result = await expenseService.AddAsync(userA, new Expense
        {
            Amount = 100m,
            Date = new DateOnly(2026, 11, 1),
            CategoryId = categoryBelongingToUserB,
        });

        Assert.False(result);
    }

    [Fact]
    public async Task GetTotalAsync_FiltersByEssentialFlag()
    {
        using var dbFactory = new TestDbContextFactory();
        var expenseService = new ExpenseService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Housing");

        await expenseService.AddAsync(userId, new Expense { Amount = 1000m, Date = new DateOnly(2026, 11, 1), CategoryId = categoryId, IsEssential = true });
        await expenseService.AddAsync(userId, new Expense { Amount = 50m, Date = new DateOnly(2026, 11, 2), CategoryId = categoryId, IsEssential = false });

        var essentialTotal = await expenseService.GetTotalAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), isEssential: true);
        var nonEssentialTotal = await expenseService.GetTotalAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), isEssential: false);
        var overallTotal = await expenseService.GetTotalAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        Assert.Equal(1000m, essentialTotal);
        Assert.Equal(50m, nonEssentialTotal);
        Assert.Equal(1050m, overallTotal);
    }

    [Fact]
    public async Task GetTotalAsync_RecurringExpense_ProjectsIntoLaterPeriods()
    {
        using var dbFactory = new TestDbContextFactory();
        var expenseService = new ExpenseService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var categoryId = await TestData.CreateCategoryAsync(dbFactory, userId, "Housing");

        await expenseService.AddAsync(userId, new Expense
        {
            Amount = 800m,
            Date = new DateOnly(2026, 8, 1),
            CategoryId = categoryId,
            IsRecurring = true,
            Frequency = BillFrequency.Monthly,
            IsEssential = true,
        });

        var novemberEssential = await expenseService.GetTotalAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), isEssential: true);

        Assert.Equal(800m, novemberEssential);
    }

    [Fact]
    public async Task GetTotalsByCategoryAsync_GroupsAndRanksDescending()
    {
        using var dbFactory = new TestDbContextFactory();
        var expenseService = new ExpenseService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var housing = await TestData.CreateCategoryAsync(dbFactory, userId, "Housing");
        var groceries = await TestData.CreateCategoryAsync(dbFactory, userId, "Groceries");
        var entertainment = await TestData.CreateCategoryAsync(dbFactory, userId, "Entertainment");

        await expenseService.AddAsync(userId, new Expense { Amount = 1000m, Date = new DateOnly(2026, 11, 2), CategoryId = housing });
        await expenseService.AddAsync(userId, new Expense { Amount = 400m, Date = new DateOnly(2026, 11, 3), CategoryId = groceries });
        await expenseService.AddAsync(userId, new Expense { Amount = 200m, Date = new DateOnly(2026, 11, 4), CategoryId = entertainment });

        var totals = await expenseService.GetTotalsByCategoryAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        Assert.Equal(3, totals.Count);
        Assert.Equal(("Housing", 1000m), totals[0]);
        Assert.Equal(("Groceries", 400m), totals[1]);
        Assert.Equal(("Entertainment", 200m), totals[2]);
    }

    [Fact]
    public async Task GetTotalsByCategoryAsync_CategoriesWithNoSpendingInPeriod_AreOmitted()
    {
        using var dbFactory = new TestDbContextFactory();
        var expenseService = new ExpenseService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var housing = await TestData.CreateCategoryAsync(dbFactory, userId, "Housing");

        // dated outside the queried period
        await expenseService.AddAsync(userId, new Expense { Amount = 1000m, Date = new DateOnly(2026, 1, 1), CategoryId = housing });

        var totals = await expenseService.GetTotalsByCategoryAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        Assert.Empty(totals);
    }
}
