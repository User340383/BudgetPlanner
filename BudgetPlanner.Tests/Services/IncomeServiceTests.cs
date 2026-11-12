using BudgetPlanner.Models;
using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

public class IncomeServiceTests
{
    [Fact]
    public async Task GetTotalAsync_OneTimeEntry_CountsOnlyWithinItsOwnPeriod()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new IncomeService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);

        await service.AddAsync(new Income { UserId = userId, Amount = 500m, Date = new DateOnly(2026, 9, 20) });

        var novemberTotal = await service.GetTotalAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var septemberTotal = await service.GetTotalAsync(userId, new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30));

        Assert.Equal(0m, novemberTotal);
        Assert.Equal(500m, septemberTotal);
    }

    [Fact]
    public async Task GetTotalAsync_RecurringEntry_ProjectsIntoLaterPeriods()
    {
        // This is the exact bug a user reported in Week 9: a recurring paycheck logged once
        // must still count toward a later month's total without being re-entered.
        using var dbFactory = new TestDbContextFactory();
        var service = new IncomeService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);

        await service.AddAsync(new Income
        {
            UserId = userId,
            Amount = 2000m,
            Date = new DateOnly(2026, 9, 15),
            IsRecurring = true,
            Frequency = BillFrequency.Monthly,
        });

        var novemberTotal = await service.GetTotalAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var decemberTotal = await service.GetTotalAsync(userId, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));

        Assert.Equal(2000m, novemberTotal);
        Assert.Equal(2000m, decemberTotal);
    }

    [Fact]
    public async Task GetTotalAsync_OnlyCountsTheRequestingUsersIncome()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new IncomeService(dbFactory);
        var userA = await TestData.CreateUserAsync(dbFactory);
        var userB = await TestData.CreateUserAsync(dbFactory);

        await service.AddAsync(new Income { UserId = userA, Amount = 1000m, Date = new DateOnly(2026, 11, 1) });
        await service.AddAsync(new Income { UserId = userB, Amount = 9999m, Date = new DateOnly(2026, 11, 1) });

        var total = await service.GetTotalAsync(userA, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));

        Assert.Equal(1000m, total);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheEntryFromFutureTotals()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new IncomeService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new Income { UserId = userId, Amount = 500m, Date = new DateOnly(2026, 11, 1) });
        var income = (await service.GetForUserAsync(userId)).Single();

        await service.DeleteAsync(userId, income.Id);

        var total = await service.GetTotalAsync(userId, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        Assert.Equal(0m, total);
    }
}
