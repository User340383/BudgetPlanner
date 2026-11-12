using BudgetPlanner.Models;
using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

public class FinancialScenarioServiceTests
{
    [Fact]
    public async Task AddAsync_StampsCreatedAtAndPersists()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new FinancialScenarioService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);

        await service.AddAsync(new FinancialScenario
        {
            UserId = userId,
            Name = "Raise",
            Description = "A $500 raise",
            IncomeAdjustment = 500m,
        });

        var scenario = (await service.GetForUserAsync(userId)).Single();
        Assert.Equal("Raise", scenario.Name);
        Assert.Equal(500m, scenario.IncomeAdjustment);
        Assert.True(scenario.CreatedAt > DateTime.MinValue);
    }

    [Fact]
    public async Task UpdateAsync_WrongUser_DoesNotModifyTheScenario()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new FinancialScenarioService(dbFactory);
        var owner = await TestData.CreateUserAsync(dbFactory);
        var attacker = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new FinancialScenario { UserId = owner, Name = "Raise", IncomeAdjustment = 500m });
        var scenario = (await service.GetForUserAsync(owner)).Single();

        var result = await service.UpdateAsync(attacker, new FinancialScenario { Id = scenario.Id, Name = "Hijacked", IncomeAdjustment = 999999m });

        Assert.False(result);
        var unchanged = (await service.GetForUserAsync(owner)).Single();
        Assert.Equal("Raise", unchanged.Name);
        Assert.Equal(500m, unchanged.IncomeAdjustment);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheScenario()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new FinancialScenarioService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new FinancialScenario { UserId = userId, Name = "Raise", IncomeAdjustment = 500m });
        var scenario = (await service.GetForUserAsync(userId)).Single();

        await service.DeleteAsync(userId, scenario.Id);

        Assert.Empty(await service.GetForUserAsync(userId));
    }
}
