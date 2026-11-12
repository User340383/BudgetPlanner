# UI (end-to-end) tests

`golden-path.js` drives a real Chromium browser (via Playwright) against a real, running
instance of the app, over its actual interactive Blazor Server circuit. This is what
`BudgetPlanner.Tests` (the xUnit suite) **cannot** exercise - that suite tests the Services
layer directly and never touches a browser, a SignalR connection, or Razor markup.

It walks through one continuous "golden path": register → categories seeded → add income,
an essential expense, a recurring bill, a budget, and a savings goal with a contribution →
confirm the dashboard reflects all of it → generate a financial plan → create and compare a
what-if scenario → log out and confirm access is blocked again.

## Setup (one-time)

```
cd tests/e2e
npm install
npx playwright install chromium
```

## Running it

**This test writes real data** (a new user account, income, expenses, etc.), so run it against
a disposable database, never your own `budgetplanner.db`. From the repository root:

```powershell
# 1. Create an isolated SQLite database (adjust the path as you like)
dotnet ef database update --connection "Data Source=$env:TEMP\e2e_test.db"

# 2. Run the app against that database on a scratch port
$env:ConnectionStrings__DefaultConnection = "Data Source=$env:TEMP\e2e_test.db"
dotnet run --urls http://localhost:5530
```

Then, in a second terminal:

```
cd tests/e2e
$env:BASE_URL = "http://localhost:5530"
node golden-path.js
```

A passing run prints `ALL CHECKS PASSED` and exits 0; a failure prints which step failed and
saves a screenshot (`golden-path-failure.png`) of the page at that point.

## Why this is separate from the xUnit suite

- `BudgetPlanner.Tests` (run via `dotnet test` from the repository root) is the unit/
  integration layer: fast, deterministic, no browser - it verifies the planning algorithm,
  recurrence math, and every service's business logic and security scoping, including the
  specific representative scenarios called for by the Week 12 milestone.
- `golden-path.js` is the UI layer: it verifies the pages are actually wired to those services
  correctly, that navigation works, that forms submit, and that a real user-facing session
  (anonymous → registered → authenticated → logged out) behaves as expected end to end.

Both matter, and neither can stand in for the other - a correct `PlanningService` doesn't
prove the Plan page calls it correctly, and a passing UI click-through doesn't prove the
underlying arithmetic is right for the cases it doesn't happen to construct.
