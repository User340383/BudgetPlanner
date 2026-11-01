namespace BudgetPlanner.Models;

public class Income
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }

    // Set only when IsRecurring is true. Date acts as the anchor occurrence, the same way
    // RecurringBill.DueDate does - the next/future occurrences are computed, not stored.
    public BillFrequency? Frequency { get; set; }

    public string? Description { get; set; }

    public ApplicationUser? User { get; set; }
}
