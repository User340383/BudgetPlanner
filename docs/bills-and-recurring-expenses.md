# Budget Planner — Bills & Recurring Expenses (Week 5)

## What's implemented

- **Bills CRUD** (`/bills`, FR-08) — create/view/edit/delete recurring bills:
  name, amount, frequency (Weekly, Bi-Weekly, Monthly, Quarterly, Yearly),
  and a due date.
- **Upcoming bills** (FR-09) — the top of the Bills page lists every bill
  whose next occurrence falls within a user-adjustable window (default 30
  days), soonest first, with its expected amount.
- **Recurring-bill forecasting, ready for the planning engine** (FR-10) — a
  "Total due in period" figure (From/To, same pattern as the Week 4
  Income/Expense pages) sums *every* occurrence of *every* bill that falls
  in the selected range, not just one per bill. A weekly bill spanning a
  month-long window correctly counts 4-5 times, for example. The full
  planning algorithm that combines this with income, expenses, budgets, and
  goals is Week 8's milestone; this week makes the underlying recurrence
  math available for it to call.

## Due-date handling

A bill's `DueDate` is its anchor date - the date it was (or will be) due at
some point - not something the user has to keep nudging forward by hand.
`RecurringBillService` computes the *next* occurrence on or after any given
date by rolling the anchor forward in frequency-sized steps
(`NextOccurrenceOnOrAfter`), and enumerates every occurrence inside a date
range the same way (`OccurrencesInRange`). Both the "Next due" column and
the period total use this, so a bill entered weeks ago with a past due date
still shows the correct upcoming date without any manual upkeep.

## How this was tested

Same approach as Week 4: a Playwright-driven real browser against an
isolated SQLite database (never the project's own `budgetplanner.db`),
because these are interactive (`@rendermode InteractiveServer`) pages that
curl can't exercise. Beyond clicking through CRUD, the test asserted the
actual math: a monthly bill anchored in the past correctly rolled forward
to its next monthly occurrence, a weekly bill rolled forward to its next
7-day boundary, a bill due almost a year out was excluded from the 30-day
upcoming list, and a mixed weekly/monthly/yearly period total matched a
hand-calculated expected value ($1,080.00) exactly. Run twice for
stability; both runs passed identically.

## Week 5 Deliverables (this milestone)

- [x] CRUD for recurring bills (FR-08)
- [x] Upcoming bills with expected amounts, adjustable lookback window (FR-09)
- [x] Recurring-bill occurrence/total calculations ready for the Week 8
      planning engine to consume (FR-10)
- [x] Verified end-to-end, including the recurrence math itself, with an
      automated browser test against an isolated database
