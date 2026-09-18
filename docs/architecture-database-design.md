# Budget Planner — System Architecture & Database Design (Week 2)

## Application Architecture

The application uses a layered architecture, as defined in the project specification
(`COMP 492 - Project Plan and Specifications.docx`, Section 10):

- **Presentation layer** — Blazor Web App (Interactive Server render mode). Razor
  components under `Components/` will provide the UI for managing financial data,
  viewing the dashboard, and working with plans and what-if scenarios.
- **Application layer** — business/planning logic under `Services/` (populated
  starting Week 3+). This layer will own budget validation, savings-goal
  calculations, scenario processing, and the financial planning algorithm, keeping
  that logic independent of both the UI and the database.
- **Data layer** — `Data/ApplicationDbContext.cs` (EF Core) and the `Models/`
  entity classes, backed by a SQLite database (`budgetplanner.db`).

Requests flow presentation → application → data and back, matching the
request/response model described in the specification. Keeping planning logic out
of the Razor components (NFR-06, Maintainability) means it can be unit tested
independently of the UI (NFR-09, Testability).

## Entities and Relationships

All financial data is scoped to a `User` (FR-02). Every other entity holds a
`UserId` foreign key back to the owning user.

| Entity | Purpose | Key relationships |
|---|---|---|
| `User` | Account owner; single-user scoping for all financial data | 1-to-many with every other entity |
| `Category` | User-defined grouping for expenses and budgets | belongs to `User`; referenced by `Expense`, `Budget` |
| `Income` | One-time or recurring income record | belongs to `User` |
| `Expense` | One-time or recurring expense record | belongs to `User`; belongs to `Category` |
| `RecurringBill` | Scheduled obligation (rent, subscriptions, etc.) | belongs to `User` |
| `Budget` | Spending limit for a category over a period | belongs to `User`; belongs to `Category` |
| `SavingsGoal` | Target amount/deadline with progress tracking | belongs to `User` |
| `FinancialScenario` | Hypothetical what-if scenario (Week 10) | belongs to `User` |

```
User (1) ──< Category (1) ──< Expense
  │                 └──────< Budget
  ├──< Income
  ├──< Expense
  ├──< RecurringBill
  ├──< Budget
  ├──< SavingsGoal
  └──< FinancialScenario
```

## Constraints

Constraints are enforced in `ApplicationDbContext.OnModelCreating` via the EF Core
Fluent API rather than data annotations, keeping validation rules in one place:

- **Required fields / lengths** — `User.DisplayName`/`Email`, `Category.Name`,
  `RecurringBill.Name`, `SavingsGoal.Name`, `FinancialScenario.Name` are required
  with bounded max lengths, satisfying NFR-04 (Data Validation).
- **Decimal precision** — all monetary fields (`Amount`, `LimitAmount`,
  `TargetAmount`, `CurrentAmount`) use `HasPrecision(18, 2)` — fixed-precision
  decimal rather than floating point, as required by the specification's Data
  Design section (Section 11).
- **Delete behavior** —
  - `User → *`: `Cascade`. Deleting a user removes all of their financial data.
  - `Category → Expense`, `Category → Budget`: `Restrict`. A category that is
    referenced by existing expenses or budgets cannot be deleted, preventing
    orphaned foreign keys.
- **Uniqueness** —
  - `User.Email` is unique.
  - `(Category.UserId, Category.Name)` is unique — a user cannot have two
    categories with the same name.
  - `(Budget.CategoryId, Budget.PeriodStart, Budget.PeriodEnd)` is unique — a
    category cannot have two budgets covering the same period.
- **Indexes** — foreign keys and common query fields (`UserId` + date fields) are
  indexed to keep period-based lookups (income/expense totals, upcoming bills)
  efficient (NFR-02, Performance).
- **`RecurringBill.Frequency`** is a `BillFrequency` enum (`Weekly`, `BiWeekly`,
  `Monthly`, `Quarterly`, `Yearly`) instead of a free-text string, so invalid
  frequency values are rejected at compile time rather than validated ad hoc.

## Data Access Layer

- **ORM:** EF Core 10 (`Microsoft.EntityFrameworkCore.Sqlite`), registered in
  `Program.cs` via `AddDbContext<ApplicationDbContext>`.
- **Database:** SQLite, connection string in `appsettings.json`
  (`Data Source=budgetplanner.db`). The `.db`/`.db-wal`/`.db-shm` files are
  git-ignored and are generated locally by running the migration.
- **Migrations:** managed with the `dotnet-ef` CLI tool, installed as a local
  tool manifest (`.config/dotnet-tools.json`) so the exact tool version is
  version-controlled with the project. The initial schema is created by the
  `InitialCreate` migration under `Migrations/`.

To recreate the database from a clean checkout:

```
dotnet tool restore
dotnet ef database update
```

## Week 2 Deliverables (this milestone)

- [x] Finalized entity relationships and navigation properties across all eight
      domain models
- [x] Database constraints defined (required fields, precision, uniqueness,
      delete behavior, indexes) via EF Core Fluent API
- [x] Initial EF Core migration (`InitialCreate`) generated and applied, creating
      `budgetplanner.db`
- [x] Data-access layer established (`ApplicationDbContext`, DI registration in
      `Program.cs`, local `dotnet-ef` tool manifest)
- [x] Architecture and data design documented (this document)
