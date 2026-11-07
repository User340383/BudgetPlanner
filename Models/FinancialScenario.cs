namespace BudgetPlanner.Models;

public class FinancialScenario
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Hypothetical dollar changes this scenario applies on top of the user's real income/required
    // expenses when generating a what-if plan (FR-21/FR-22) - e.g. +500 to model a raise, or +150
    // to model a new required expense. Positive or negative; never written back to real Income/
    // Expense records, so the user's actual financial data is untouched (FR-21).
    public decimal IncomeAdjustment { get; set; }
    public decimal ExpenseAdjustment { get; set; }

    public ApplicationUser? User { get; set; }
}
