# Budget Planner — Testing & Refinement (Week 12)

## What's implemented

This milestone is about the project's testability and correctness, not a new
user-facing feature (NFR-09: "financial calculations and planning logic shall
be structured so they can be tested independently using defined test cases").
Up through Week 11, every service was verified manually each week - real but
disposable - and never left behind as something that runs again automatically.
Week 12 turns that manual verification into a permanent, repeatable suite at
two layers, fixes the real defects that writing it surfaced, and removes a
testability gap that was blocking deterministic date-based tests.

- **`BudgetPlanner.Tests`** - a new xUnit project (`dotnet test` from the repo
  root), 55 tests covering every service: `CategoryService`, `IncomeService`,
  `ExpenseService`, `RecurringBillService`, `RecurrencePattern` (the shared
  recurrence-projection helper, across all `BillFrequency` values and its
  month-end-clamping edge case), `BudgetService`, `SavingsGoalService`,
  `FinancialScenarioService`, and - the core of the milestone -
  `PlanningService`, with the exact Week 8 "representative financial
  scenario" (required obligations first, goals allocated by priority with
  shortfall detection, discretionary budgets scaled proportionally) ported
  into a fast, deterministic regression test, plus the Week 9 manual-override
  and Week 10 what-if behaviors.
- **`tests/e2e/golden-path.js`** - a committed Playwright script driving a
  real browser against a real running instance of the app: register → default
  categories seeded → add income/expense/bill/budget/goal+contribution →
  dashboard reflects all of it → generate a plan → compare a what-if scenario
  → log out re-blocks access. This exercises the UI and routing layer that
  the unit suite, by design, never touches. See `tests/e2e/README.md` for how
  to run it against a disposable database.
- **A `TimeProvider` refactor** for testability. `BudgetService` (run-rate
  projection) and `SavingsGoalService` (overdue/reached checks) both called
  `DateTime.Today` directly, which made their date-dependent logic impossible
  to pin to a known date in a test. Both now take `TimeProvider` via DI
  (registered as `TimeProvider.System` in `Program.cs`, so production
  behavior is unchanged), and tests use a `FakeTimeProvider` fixed to an
  arbitrary date instead.
- A root `BudgetPlanner.sln` so `dotnet build`/`dotnet test` work from the
  repository root with both projects, without changing how `dotnet run`
  resolves the startup project.

## A real defect found and fixed

Writing `BudgetServiceTests` surfaced an actual production bug, not a test
mistake: `BudgetService.GetStatusesForUserAsync` computed "actual spent" for
a category by querying `Expense.Date` directly between the budget's period
start/end. That's correct for a plain, one-time expense, but it silently
skipped a **recurring** expense whose anchor date falls outside the budget's
period while its *projected occurrence* falls inside it - exactly the
projection logic Week 9 built into `ExpenseService`/`RecurrencePattern` and
which the Planning Engine already relies on. The budget page could show a
category as under-budget while the same spending was correctly counted
everywhere else (the Expenses list, the Planning Engine's required
obligations).

Fixed by adding `ExpenseService.GetTotalForCategoryAsync(userId, categoryId,
start, end)` - recurrence-aware, reusing the same projection math as
everything else - and having `BudgetService` call it instead of its own raw
query. Covered by a dedicated regression test
(`GetStatusesForUserAsync_RecurringExpenseAnchoredBeforeThePeriod_StillCountsTowardActualSpent`)
that anchors a recurring $800/month expense in August against a November
budget period and asserts the $800 still counts.

## Validation and error-handling pass

The milestone text also calls for "improve[d] validation and error handling,"
separate from the test suite above. Rather than guess, every page's form was
read against the others looking for inconsistencies - fields that validate
somewhere but not somewhere else doing the same job - and each candidate was
verified live in a browser (not just reasoned about), since that's what
caught the real `BudgetService` defect above and a real dark-mode contrast
bug in Week 11.

- **Category rename had no length limit.** The "add category" form enforces
  `[StringLength(100)]` (documented as satisfying NFR-04), but the inline
  rename control is a plain `<input>`, not wired to that `EditForm`'s
  validator, so it silently accepted names of any length - exactly the "long
  text breaks the layout" class of bug already found once, in the Week 8
  Expenses table. Fixed with a matching `maxlength="100"` plus a server-side
  length check in `SaveRenameAsync` (`Categories.razor`), since an HTML
  `maxlength` alone doesn't stop a pasted or JS-injected value.
- **Bills' "upcoming within ___ days" field accepted zero/negative values**,
  unlike the dashboard's otherwise-identical control, which already guards
  `days > 0` before accepting user input. A negative window doesn't crash
  anything (the recurrence math just returns no results), but it's a
  confusing dead end with no explanation. Fixed by bringing `Bills.razor`'s
  control in line with the dashboard's validated pattern.
- **The Plan and What-If pages had no period-order guard.** `Budgets.razor`
  already rejects `PeriodEnd < PeriodStart` with a clear message, but
  `Plan.razor`'s "Generate plan" and `WhatIf.razor`'s scenario comparison
  didn't - a reversed date range silently produced a plan with every total
  at zero rather than an explanation. Fixed by adding the same guard and
  message to both.

Each fix was verified against a real, running instance, not just read: a
category name force-pasted past the HTML `maxlength` is rejected with the
new message; typing a negative "within the next" value is rejected and the
upcoming-bills list keeps showing a bill that a negative window would
otherwise have hidden (confirming the rejection isn't just cosmetic); and a
reversed period range on both the Plan and What-If pages now shows the
guard message instead of a blank-looking plan.

## How this was tested

- `dotnet test` from the repository root: all 55 tests pass. Each test uses
  its own in-memory SQLite database (`TestDbContextFactory`) so tests never
  touch each other's data or the real `budgetplanner.db`, and foreign-key
  enforcement (SQLite) is respected by always creating a real
  `ApplicationUser` row first.
- The `PlanningServiceTests` scenario was checked by hand against the
  original Week 8 manual walkthrough's numbers before trusting the assertion
  (Income $3,000; Rent $1,000/mo; essential $200; non-essential $50 excluded;
  Vacation Fund fully funded at $666.67; New Car capped at the $1,133.33
  leftover and flagged as a shortfall; Groceries budget scaled to $0).
- `tests/e2e/golden-path.js` was run twice in a row against an isolated
  SQLite database on a scratch port, both runs passing identically, before
  committing it - the same stability bar used for every prior week's manual
  Playwright checks.
- Deliberately re-verified one test's own arithmetic by hand before trusting
  it (a run-rate projection test: elapsed/total days and the projected total
  were recomputed from the test's actual dates rather than copied from an
  older, superficially similar test) - a reminder that a passing assertion
  only proves what it was actually told to check.

## Week 12 Deliverables (this milestone)

- [x] Unit tests for all services, with special attention to the Planning
      Engine's representative financial scenarios (NFR-09)
- [x] Integration-level tests via the recurrence-aware budget regression
      test, confirming services agree with each other, not just internally
- [x] A committed, repeatable UI/E2E test (`tests/e2e/golden-path.js`),
      distinct from the ad-hoc manual browser checks used in every prior week
- [x] A real defect found and fixed: `BudgetService` ignoring recurring
      expenses anchored outside a budget's period
- [x] Validation and error handling improved and made consistent across
      pages: category renaming, the Bills "upcoming" window, and the Plan/
      What-If period pickers
- [x] A testability gap closed: `DateTime.Today` replaced with injected
      `TimeProvider` in `BudgetService` and `SavingsGoalService`, enabling
      deterministic date-based tests going forward
- [x] All 55 xUnit tests and both E2E runs pass
