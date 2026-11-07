using BudgetPlanner.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityUserContext<ApplicationUser, int>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Income> Incomes => Set<Income>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<RecurringBill> RecurringBills => Set<RecurringBill>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<SavingsContribution> SavingsContributions => Set<SavingsContribution>();
    public DbSet<FinancialScenario> FinancialScenarios => Set<FinancialScenario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ----- ApplicationUser -----
        // Identity's own OnModelCreating (called above) already configures the AspNetUsers
        // table, its keys, and the unique index on normalized username/email.
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.DisplayName).IsRequired().HasMaxLength(100);
        });

        // ----- Category -----
        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).IsRequired().HasMaxLength(100);

            entity.HasOne(c => c.User)
                .WithMany(u => u.Categories)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // A user cannot have two categories with the same name.
            entity.HasIndex(c => new { c.UserId, c.Name }).IsUnique();
        });

        // ----- Income -----
        modelBuilder.Entity<Income>(entity =>
        {
            entity.Property(i => i.Amount).HasPrecision(18, 2);
            entity.Property(i => i.Description).HasMaxLength(250);
            entity.Property(i => i.Frequency).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(i => i.User)
                .WithMany(u => u.Incomes)
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(i => new { i.UserId, i.Date });
        });

        // ----- Expense -----
        modelBuilder.Entity<Expense>(entity =>
        {
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.Property(e => e.Description).HasMaxLength(250);
            entity.Property(e => e.Frequency).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(e => e.User)
                .WithMany(u => u.Expenses)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // A category in use cannot be deleted out from under existing expenses.
            entity.HasOne(e => e.Category)
                .WithMany(c => c.Expenses)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.UserId, e.Date });
            entity.HasIndex(e => e.CategoryId);
        });

        // ----- RecurringBill -----
        modelBuilder.Entity<RecurringBill>(entity =>
        {
            entity.Property(b => b.Name).IsRequired().HasMaxLength(100);
            entity.Property(b => b.Amount).HasPrecision(18, 2);
            entity.Property(b => b.Frequency).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(b => b.User)
                .WithMany(u => u.RecurringBills)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(b => new { b.UserId, b.DueDate });
        });

        // ----- Budget -----
        modelBuilder.Entity<Budget>(entity =>
        {
            entity.Property(b => b.LimitAmount).HasPrecision(18, 2);

            entity.HasOne(b => b.User)
                .WithMany(u => u.Budgets)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // A category in use cannot be deleted out from under existing budgets.
            entity.HasOne(b => b.Category)
                .WithMany(c => c.Budgets)
                .HasForeignKey(b => b.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // A category cannot have two budgets covering the same period.
            entity.HasIndex(b => new { b.CategoryId, b.PeriodStart, b.PeriodEnd }).IsUnique();
        });

        // ----- SavingsGoal -----
        modelBuilder.Entity<SavingsGoal>(entity =>
        {
            entity.Property(g => g.Name).IsRequired().HasMaxLength(100);
            entity.Property(g => g.TargetAmount).HasPrecision(18, 2);

            entity.HasOne(g => g.User)
                .WithMany(u => u.SavingsGoals)
                .HasForeignKey(g => g.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(g => g.UserId);
        });

        // ----- SavingsContribution -----
        // Progress (FR-15) and the projected completion date (FR-16) are both derived from
        // these records rather than a single mutable running total, so there's an actual
        // contribution history to compute a rate from.
        modelBuilder.Entity<SavingsContribution>(entity =>
        {
            entity.Property(c => c.Amount).HasPrecision(18, 2);

            entity.HasOne(c => c.SavingsGoal)
                .WithMany(g => g.Contributions)
                .HasForeignKey(c => c.SavingsGoalId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(c => new { c.SavingsGoalId, c.Date });
        });

        // ----- FinancialScenario -----
        modelBuilder.Entity<FinancialScenario>(entity =>
        {
            entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Description).HasMaxLength(500);
            entity.Property(s => s.IncomeAdjustment).HasPrecision(18, 2);
            entity.Property(s => s.ExpenseAdjustment).HasPrecision(18, 2);

            entity.HasOne(s => s.User)
                .WithMany(u => u.FinancialScenarios)
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(s => s.UserId);
        });
    }
}
