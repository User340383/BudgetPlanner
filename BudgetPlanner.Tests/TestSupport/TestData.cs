using BudgetPlanner.Data;
using BudgetPlanner.Models;

namespace BudgetPlanner.Tests.TestSupport;

public static class TestData
{
    // EF Core's Sqlite provider enforces foreign keys, so every test needs a real AspNetUsers
    // row before inserting anything that references a UserId - this is the minimal one.
    public static async Task<int> CreateUserAsync(TestDbContextFactory dbFactory, string? email = null)
    {
        await using var db = dbFactory.CreateDbContext();
        var user = new ApplicationUser
        {
            DisplayName = "Test User",
            UserName = email ?? $"user{Guid.NewGuid():N}@example.com",
            Email = email ?? $"user{Guid.NewGuid():N}@example.com"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    public static async Task<int> CreateCategoryAsync(TestDbContextFactory dbFactory, int userId, string name)
    {
        await using var db = dbFactory.CreateDbContext();
        var category = new Category { UserId = userId, Name = name };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return category.Id;
    }
}
