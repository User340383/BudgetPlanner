using BudgetPlanner.Models;
using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

public class SavingsGoalServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    private static SavingsGoalService CreateService(TestDbContextFactory dbFactory) =>
        new(dbFactory, new FakeTimeProvider(Today));

    [Fact]
    public async Task GetStatusesForUserAsync_NoContributionsYet_HasNoProjectionButIsInProgress()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = CreateService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new SavingsGoal { UserId = userId, Name = "Vacation", TargetAmount = 1000m, Deadline = new DateOnly(2027, 6, 1), Priority = 1 });

        var status = (await service.GetStatusesForUserAsync(userId)).Single();

        Assert.False(status.IsComplete);
        Assert.False(status.IsOverdue);
        Assert.Null(status.ProjectedCompletionDate);
        Assert.Equal(0m, status.CurrentAmount);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_ProjectedCompletionDate_MatchesTheContributionRate()
    {
        // $200 contributed 10 days ago against a $1000 target: $20/day rate, $800 remaining,
        // so 40 more days needed from today.
        using var dbFactory = new TestDbContextFactory();
        var service = CreateService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new SavingsGoal { UserId = userId, Name = "Vacation", TargetAmount = 1000m, Deadline = new DateOnly(2027, 6, 1), Priority = 1 });
        var goal = (await service.GetForUserAsync(userId)).Single();
        await service.AddContributionAsync(userId, goal.Id, 200m, Today.AddDays(-10));

        var status = (await service.GetStatusesForUserAsync(userId)).Single();

        Assert.Equal(200m, status.CurrentAmount);
        Assert.Equal(20.0, status.ProgressPercent, precision: 2);
        Assert.Equal(Today.AddDays(40), status.ProjectedCompletionDate);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_ContributionsMeetingTarget_IsCompleteWithNoStaleProjection()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = CreateService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new SavingsGoal { UserId = userId, Name = "Vacation", TargetAmount = 1000m, Deadline = new DateOnly(2027, 6, 1), Priority = 1 });
        var goal = (await service.GetForUserAsync(userId)).Single();
        await service.AddContributionAsync(userId, goal.Id, 1000m, Today.AddDays(-5));

        var status = (await service.GetStatusesForUserAsync(userId)).Single();

        Assert.True(status.IsComplete);
        Assert.Equal(100.0, status.ProgressPercent, precision: 2);
        Assert.Null(status.ProjectedCompletionDate);
    }

    [Fact]
    public async Task GetStatusesForUserAsync_PastDeadlineWithoutReachingTarget_IsOverdue()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = CreateService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new SavingsGoal { UserId = userId, Name = "New Laptop", TargetAmount = 500m, Deadline = new DateOnly(2026, 1, 1), Priority = 1 });

        var status = (await service.GetStatusesForUserAsync(userId)).Single();

        Assert.True(status.IsOverdue);
        Assert.False(status.IsComplete);
    }

    [Fact]
    public async Task DeleteContributionAsync_RecalculatesCurrentAmount()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = CreateService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new SavingsGoal { UserId = userId, Name = "Vacation", TargetAmount = 1000m, Deadline = new DateOnly(2027, 6, 1), Priority = 1 });
        var goal = (await service.GetForUserAsync(userId)).Single();
        await service.AddContributionAsync(userId, goal.Id, 200m, Today.AddDays(-10));
        await service.AddContributionAsync(userId, goal.Id, 800m, Today);
        var contribution = (await service.GetContributionsAsync(userId, goal.Id)).Single(c => c.Amount == 800m);

        await service.DeleteContributionAsync(userId, contribution.Id);

        var status = (await service.GetStatusesForUserAsync(userId)).Single();
        Assert.Equal(200m, status.CurrentAmount);
    }

    [Fact]
    public async Task DeleteAsync_CascadesToItsContributions()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = CreateService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new SavingsGoal { UserId = userId, Name = "Vacation", TargetAmount = 1000m, Deadline = new DateOnly(2027, 6, 1), Priority = 1 });
        var goal = (await service.GetForUserAsync(userId)).Single();
        await service.AddContributionAsync(userId, goal.Id, 200m, Today);

        await service.DeleteAsync(userId, goal.Id);

        Assert.Empty(await service.GetForUserAsync(userId));
        Assert.Empty(await service.GetContributionsAsync(userId, goal.Id));
    }
}
