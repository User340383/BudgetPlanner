using BudgetPlanner.Data;
using BudgetPlanner.Models;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Services;

public class CategoryService(IDbContextFactory<ApplicationDbContext> dbFactory)
{
    // FR-05: expenses may be assigned to "user-defined or system-provided" categories -
    // every new account gets these as a starting point and can rename/delete/add to them freely.
    public static readonly string[] DefaultCategoryNames =
        ["Housing", "Utilities", "Groceries", "Transportation", "Insurance", "Entertainment", "Other"];

    public async Task<List<Category>> GetForUserAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Categories.Where(c => c.UserId == userId).OrderBy(c => c.Name).ToListAsync(ct);
    }

    public async Task SeedDefaultsAsync(int userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.Categories.AddRange(DefaultCategoryNames.Select(name => new Category { UserId = userId, Name = name }));
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> AddAsync(int userId, string name, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.Categories.Add(new Category { UserId = userId, Name = name });
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            // Unique (UserId, Name) index violation - the user already has a category with this name.
            return false;
        }
    }

    public async Task<bool> RenameAsync(int userId, int categoryId, string name, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId && c.UserId == userId, ct);
        if (category is null)
        {
            return false;
        }

        category.Name = name;
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    // Returns false when the category is still referenced by an expense/budget (FK delete restriction).
    public async Task<bool> DeleteAsync(int userId, int categoryId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId && c.UserId == userId, ct);
        if (category is null)
        {
            return true;
        }

        db.Categories.Remove(category);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }
}
