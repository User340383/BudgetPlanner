namespace BudgetPlanner.Models;

public class SavingsContribution
{
    public int Id { get; set; }
    public int SavingsGoalId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }

    public SavingsGoal? SavingsGoal { get; set; }
}
