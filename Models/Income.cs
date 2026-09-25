namespace BudgetPlanner.Models;

public class Income
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
    public string? Description { get; set; }

    public ApplicationUser? User { get; set; }
}
