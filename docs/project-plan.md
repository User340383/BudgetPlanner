# Budget Planner — Project Plan (Week 1)

## Project Title
Smart Personal Finance and Budget Planning System ("Budget Planner")

## Goals
Build a web-based application that helps a single user organize personal finances and
generate a realistic monthly budget. The system records income, expenses, recurring
bills, savings goals, and budget limits, then uses that information to produce a
recommended monthly plan, track progress, warn about exceeded constraints, and let the
user compare hypothetical ("what-if") changes to their finances. The project favors a
functional planning system over a simple expense tracker.

## Users
- **Primary user:** an individual managing their own personal finances (single-user
  tool, not a household/multi-user or business accounting system).
- The user manually enters all financial data — there is no bank or institution
  integration.

## Scope
**In scope:** user accounts, income/expense tracking (recurring and one-time),
recurring bills, budget categories and limits, savings goals, a financial planning
engine, what-if scenario analysis, and a dashboard/reporting view.

**Out of scope:** bank/financial-institution integration, real-time transactions,
investment management, tax preparation, credit scoring, loan applications, and
professional financial advice.

## Functional Requirements (summary)
- **User management:** create/manage an account; all data scoped to the owning user.
- **Income & expenses:** CRUD for income and expenses, categorization, recurring vs.
  one-time entries, period totals.
- **Bills:** CRUD for recurring bills, upcoming-bill visibility, inclusion in the plan.
- **Budgets:** category spending limits, actual-vs-limit comparison, over-limit
  notifications.
- **Savings goals:** target amount/deadline, progress tracking, projected completion
  date.
- **Planning engine:** generate a recommended monthly plan prioritizing required
  obligations before discretionary spending; flag shortfalls; allow regeneration after
  edits.
- **What-if scenarios:** hypothetical changes evaluated without mutating real data,
  compared against the current plan.
- **Dashboard/reporting:** summary view with visualizations, reviewable by period.

Full numbered requirements (FR-01…FR-26) and non-functional requirements
(NFR-01…NFR-09) are defined in the course specification document
(`COMP 492 - Project Plan and Specifications.docx`).

## Technology Stack
- **Framework:** ASP.NET Core with Blazor (Interactive Server render mode), .NET 10
- **Database:** SQLite (relational, file-based — sufficient for a single-user capstone
  project)
- **Data access:** Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite`)
- **Source control:** Git

## Initial Project Structure
```
BudgetPlanner/
├── Components/       # Razor components (pages, layout) — from Blazor template
├── Models/           # Domain entities: User, Income, Expense, Category,
│                     #   RecurringBill, Budget, SavingsGoal, FinancialScenario
├── Data/             # ApplicationDbContext and EF Core configuration
├── Services/         # Business/planning logic (populated in later weeks)
├── docs/             # Project planning documentation
├── wwwroot/          # Static assets
└── Program.cs        # App startup/configuration
```

Entity relationships, migrations, and schema constraints were deferred to Week 2
(System Architecture & Database Design) per the milestone schedule — see
`architecture-database-design.md`.

## Week 1 Deliverables (this milestone)
- [x] Finalized goals, users, scope, functional requirements, and technology stack
      (this document)
- [x] Initial project structure (Models/Data/Services folders, Blazor Web App scaffold)
- [x] Development environment set up (.NET 10 SDK, EF Core + SQLite packages)
- [x] Source-control repository initialized
