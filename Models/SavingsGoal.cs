namespace BudgetPlanner.Models;

public class SavingsGoal
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    public DateOnly Deadline { get; set; }
    public int Priority { get; set; }

    public ApplicationUser? User { get; set; }
    public ICollection<SavingsContribution> Contributions { get; set; } = new List<SavingsContribution>();
}
