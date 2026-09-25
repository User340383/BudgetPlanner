namespace BudgetPlanner.Models;

public class RecurringBill
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public BillFrequency Frequency { get; set; }
    public DateOnly DueDate { get; set; }

    public ApplicationUser? User { get; set; }
}
