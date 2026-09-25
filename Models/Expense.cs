namespace BudgetPlanner.Models;

public class Expense
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int CategoryId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
    public bool IsEssential { get; set; }
    public string? Description { get; set; }

    public ApplicationUser? User { get; set; }
    public Category? Category { get; set; }
}
