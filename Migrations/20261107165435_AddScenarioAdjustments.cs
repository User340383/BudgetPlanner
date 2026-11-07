using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BudgetPlanner.Migrations
{
    /// <inheritdoc />
    public partial class AddScenarioAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ExpenseAdjustment",
                table: "FinancialScenarios",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IncomeAdjustment",
                table: "FinancialScenarios",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExpenseAdjustment",
                table: "FinancialScenarios");

            migrationBuilder.DropColumn(
                name: "IncomeAdjustment",
                table: "FinancialScenarios");
        }
    }
}
