using BudgetPlanner.Models;
using BudgetPlanner.Services;
using BudgetPlanner.Tests.TestSupport;

namespace BudgetPlanner.Tests.Services;

public class RecurringBillServiceTests
{
    [Fact]
    public async Task GetUpcomingAsync_OnlyIncludesBillsWithinTheWindow_SortedSoonestFirst()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new RecurringBillService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var today = new DateOnly(2026, 11, 10);

        await service.AddAsync(new RecurringBill { UserId = userId, Name = "Streaming", Amount = 20m, Frequency = BillFrequency.Weekly, DueDate = new DateOnly(2026, 11, 8) }); // next: 11/15
        await service.AddAsync(new RecurringBill { UserId = userId, Name = "Rent", Amount = 1000m, Frequency = BillFrequency.Monthly, DueDate = new DateOnly(2026, 11, 1) }); // next: 12/1
        await service.AddAsync(new RecurringBill { UserId = userId, Name = "Insurance", Amount = 300m, Frequency = BillFrequency.Yearly, DueDate = new DateOnly(2027, 2, 1) }); // next: 2027-02-01, far out

        var upcoming = await service.GetUpcomingAsync(userId, today, withinDays: 30);

        Assert.Equal(2, upcoming.Count);
        Assert.Equal("Streaming", upcoming[0].Bill.Name);
        Assert.Equal(new DateOnly(2026, 11, 15), upcoming[0].NextDueDate);
        Assert.Equal("Rent", upcoming[1].Bill.Name);
        Assert.Equal(new DateOnly(2026, 12, 1), upcoming[1].NextDueDate);
    }

    [Fact]
    public async Task GetTotalDueInPeriodAsync_CountsEveryOccurrenceNotJustOnePerBill()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new RecurringBillService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);

        // Weekly $20 bill: 4 occurrences fall in a month-long window (Week 5 scenario).
        await service.AddAsync(new RecurringBill { UserId = userId, Name = "Streaming", Amount = 20m, Frequency = BillFrequency.Weekly, DueDate = new DateOnly(2026, 10, 8) });
        // Monthly $1000 bill: exactly 1 occurrence.
        await service.AddAsync(new RecurringBill { UserId = userId, Name = "Rent", Amount = 1000m, Frequency = BillFrequency.Monthly, DueDate = new DateOnly(2026, 11, 1) });

        var total = await service.GetTotalDueInPeriodAsync(userId, new DateOnly(2026, 10, 10), new DateOnly(2026, 11, 10));

        // Streaming occurrences in [10/10, 11/10]: 10/15, 10/22, 10/29, 11/5 = 4 x $20 = $80
        // Rent occurrences in range: 11/1 = 1 x $1000 = $1000
        Assert.Equal(1080m, total);
    }

    [Fact]
    public async Task UpdateAsync_UnknownBillOrWrongUser_ReturnsFalse()
    {
        using var dbFactory = new TestDbContextFactory();
        var service = new RecurringBillService(dbFactory);
        var userId = await TestData.CreateUserAsync(dbFactory);
        var otherUserId = await TestData.CreateUserAsync(dbFactory);
        await service.AddAsync(new RecurringBill { UserId = userId, Name = "Rent", Amount = 1000m, Frequency = BillFrequency.Monthly, DueDate = new DateOnly(2026, 11, 1) });
        var bill = (await service.GetForUserAsync(userId)).Single();

        var result = await service.UpdateAsync(otherUserId, new RecurringBill
        {
            Id = bill.Id,
            Name = "Hijacked",
            Amount = 1m,
            Frequency = BillFrequency.Yearly,
            DueDate = new DateOnly(2026, 11, 1),
        });

        Assert.False(result);
        var unchanged = (await service.GetForUserAsync(userId)).Single();
        Assert.Equal("Rent", unchanged.Name);
    }
}
