using Microsoft.AspNetCore.Identity;

namespace BudgetPlanner.Models;

public class ApplicationUser : IdentityUser<int>
{
    public string DisplayName { get; set; } = string.Empty;

    public ICollection<Category> Categories { get; set; } = new List<Category>();
    public ICollection<Income> Incomes { get; set; } = new List<Income>();
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();
    public ICollection<RecurringBill> RecurringBills { get; set; } = new List<RecurringBill>();
    public ICollection<Budget> Budgets { get; set; } = new List<Budget>();
    public ICollection<SavingsGoal> SavingsGoals { get; set; } = new List<SavingsGoal>();
    public ICollection<FinancialScenario> FinancialScenarios { get; set; } = new List<FinancialScenario>();
}
