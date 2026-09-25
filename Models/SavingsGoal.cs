namespace BudgetPlanner.Models;

public class SavingsGoal
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public decimal CurrentAmount { get; set; }
    public DateOnly Deadline { get; set; }
    public int Priority { get; set; }

    public ApplicationUser? User { get; set; }
}
