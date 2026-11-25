# Budget Planner

**Smart Personal Finance and Budget Planning System** — a web application for
managing personal finances and generating a realistic, prioritized monthly
financial plan. Built as a 13-week academic capstone project (COMP 492).

A single user records their income, expenses, recurring bills, budgets, and
savings goals. The application uses that data to generate a recommended
monthly plan — required obligations first, then savings goals by priority,
then discretionary spending — flags shortfalls and conflicting goals, and
lets the user compare hypothetical "what-if" changes against their current
plan without touching their real data.

## Tech stack

- **ASP.NET Core Blazor** (Interactive Server render mode), **.NET 10**
- **SQLite** via **Entity Framework Core** (code-first migrations)
- **ASP.NET Core Identity** for authentication, with per-user data isolation
  enforced in every service, not just the UI
- **xUnit** for unit/integration tests; **Playwright** for browser-driven
  end-to-end tests

## Getting started

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/User340383/BudgetPlanner.git
cd BudgetPlanner
dotnet tool restore        # installs dotnet-ef locally, pinned in .config/dotnet-tools.json
dotnet ef database update  # creates budgetplanner.db and applies all migrations
dotnet run
```

Open the URL printed in the console, register an account, and either enter
your own data or click **Load sample data** on the empty dashboard to
populate a realistic demo scenario in one click (recurring income, bills,
budgets in several states, savings goals with contribution history, and a
couple of what-if scenarios) — see
[Demonstration data](#demonstration-data) below.

## Running the tests

```bash
dotnet test                     # BudgetPlanner.Tests - 55 unit/integration tests
```

The unit suite covers every service in isolation, with particular attention
to the Planning Engine's representative financial scenarios. It uses an
in-memory SQLite database per test and a fake `TimeProvider` so date-
dependent logic (run-rate projections, overdue checks) can be tested against
a fixed date.

A separate, committed Playwright end-to-end suite drives a real browser
through the full application — see
[`tests/e2e/README.md`](tests/e2e/README.md) for how to run it against a
disposable database (never your own `budgetplanner.db`).

## Demonstration data

The dashboard shows a **Load sample data** button whenever the signed-in
account has no financial data at all. Clicking it seeds a realistic,
intentionally varied scenario in one step — enough recurring income and
essential expenses to drive the Planning Engine, bills due both inside and
outside the dashboard's default 14-day window, budgets in every status
(under, close to, and over their limit), two savings goals with enough
contribution history to project a completion date, and two contrasting
what-if scenarios (a raise vs. a new required expense) — so every page has
something meaningful to show without hand-entering a dozen records first.
It's additive and never deletes existing data; for a clean run, register a
fresh account and click it once.

## Project structure

```
BudgetPlanner/
├── Components/Pages/   # Razor pages - one per feature area (Income, Bills, Plan, ...)
├── Models/              # Domain entities (Income, Expense, Budget, SavingsGoal, ...)
├── Data/                # ApplicationDbContext and EF Core configuration
├── Services/            # Business/planning logic, independent of the UI (NFR-09)
├── Migrations/          # EF Core code-first migrations
├── BudgetPlanner.Tests/ # xUnit unit/integration tests
├── tests/e2e/           # Playwright end-to-end browser test
└── docs/                # Weekly design docs and the course specification
```

Business logic lives entirely in `Services/` and is injected into Razor
components rather than written inline, so the Planning Engine and every
other service can be — and is — unit tested without a browser or a UI.

## Documentation

Each week of the 13-week schedule has its own design doc under `docs/`,
written as the feature was built rather than after the fact — what was
implemented, how it was verified, and (from Week 8 onward, once there was
real logic to break) what defects were found and fixed along the way:

| Week | Milestone | Doc |
|---|---|---|
| 1 | Project Setup & Requirements | [project-plan.md](docs/project-plan.md) |
| 2 | System Architecture & Database Design | [architecture-database-design.md](docs/architecture-database-design.md) |
| 3 | User Accounts & Financial Profiles | [user-accounts-and-profiles.md](docs/user-accounts-and-profiles.md) |
| 4 | Income & Expense Management | [income-expense-management.md](docs/income-expense-management.md) |
| 5 | Bills & Recurring Expenses | [bills-and-recurring-expenses.md](docs/bills-and-recurring-expenses.md) |
| 6 | Budget Management | [budget-management.md](docs/budget-management.md) |
| 7 | Savings & Financial Goals | [savings-and-financial-goals.md](docs/savings-and-financial-goals.md) |
| 8 | Financial Planning Engine | [financial-planning-engine.md](docs/financial-planning-engine.md) |
| 9 | Plan Modification & Constraint Handling | [plan-modification-and-constraints.md](docs/plan-modification-and-constraints.md) |
| 10 | What-If Scenario Analysis | [what-if-scenario-analysis.md](docs/what-if-scenario-analysis.md) |
| 11 | Dashboard & Reports | [dashboard-and-reports.md](docs/dashboard-and-reports.md) |
| 12 | Testing & Refinement | [testing-and-refinement.md](docs/testing-and-refinement.md) |
| 13 | Finalization & Presentation | [finalization-and-presentation.md](docs/finalization-and-presentation.md) |

The full numbered functional and non-functional requirements (FR-01…FR-26,
NFR-01…NFR-09) are defined in the course specification,
[`COMP 492 - Project Plan and Specifications.docx`](docs/COMP%20492%20-%20Project%20Plan%20and%20Specifications.docx).

## Scope

**In scope:** user accounts, income/expense tracking (recurring and
one-time), recurring bills, budget categories and limits, savings goals, a
financial planning engine, what-if scenario analysis, and a dashboard with
visual reports.

**Out of scope** (by design, per the course specification): bank/financial-
institution integration, real-time transactions, investment management, tax
preparation, credit scoring, loan applications, and professional financial
advice. All financial data is entered manually by the user.
