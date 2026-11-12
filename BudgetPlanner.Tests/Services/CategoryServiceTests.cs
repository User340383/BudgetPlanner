using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

public class CategoryServiceTests
{
    [Fact]
    public async Task AddAsync_DuplicateNameForSameUser_IsRejected()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new CategoryService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);

        var first = await service.AddAsync(userId, "Groceries");
        var second = await service.AddAsync(userId, "Groceries");

        Assert.True(first);
        Assert.False(second);
        Assert.Single(await service.GetForUserAsync(userId));
    }

    [Fact]
    public async Task AddAsync_SameNameForDifferentUsers_IsAllowed()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new CategoryService(dbFactory);
        var userA = await TestData.CreateUserAsync(dbFactory);
        var userB = await TestData.CreateUserAsync(dbFactory);

        var firstUserResult = await service.AddAsync(userA, "Groceries");
        var secondUserResult = await service.AddAsync(userB, "Groceries");

        Assert.True(firstUserResult);
        Assert.True(secondUserResult);
    }

    [Fact]
    public async Task DeleteAsync_CategoryNotInUse_Succeeds()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new CategoryService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(userId, "Entertainment");
        var category = (await service.GetForUserAsync(userId)).Single();

        var result = await service.DeleteAsync(userId, category.Id);

        Assert.True(result);
        Assert.Empty(await service.GetForUserAsync(userId));
    }

    [Fact]
    public async Task DeleteAsync_CategoryReferencedByAnExpense_IsBlockedByTheForeignKey()
    {
        using var dbFactory = new TestDbContextFactory();
        var categoryService = new CategoryService(dbFactory);
        var expenseService = new ExpenseService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await categoryService.AddAsync(userId, "Housing");
        var category = (await categoryService.GetForUserAsync(userId)).Single();

        await expenseService.AddAsync(userId, new BudgetPlanner.Models.Expense
        {
            Amount = 100m,
            Date = new DateOnly(2026, 11, 1),
            CategoryId = category.Id,
        });

        var result = await categoryService.DeleteAsync(userId, category.Id);

        Assert.False(result);
        Assert.Single(await categoryService.GetForUserAsync(userId));
    }

    [Fact]
    public async Task RenameAsync_ToAnAlreadyUsedName_IsRejected()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new CategoryService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(userId, "Groceries");
        await service.AddAsync(userId, "Entertainment");
        var entertainment = (await service.GetForUserAsync(userId)).Single(c => c.Name == "Entertainment");

        var result = await service.RenameAsync(userId, entertainment.Id, "Groceries");

        Assert.False(result);
    }

    [Fact]
    public async Task SeedDefaultsAsync_CreatesAllSevenDefaultCategories()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new CategoryService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);

        await service.SeedDefaultsAsync(userId);

        var categories = await service.GetForUserAsync(userId);
        Assert.Equal(CategoryService.DefaultCategoryNames.Length, categories.Count);
        foreach (var name in CategoryService.DefaultCategoryNames)
        {
            Assert.Contains(categories, c => c.Name == name);
        }
    }
}
