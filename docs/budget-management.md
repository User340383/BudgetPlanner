# Budget Planner — Budget Management (Week 6)

## What's implemented

- **Budgets CRUD** (`/budgets`, FR-11) — create/view/edit/delete spending
  limits for a category over a period (any start/end date, not just
  calendar months). A category can't have two budgets covering the exact
  same period (the Week 2 unique index on `(CategoryId, PeriodStart,
  PeriodEnd)`); attempting that shows a friendly message instead of an
  error page, the same pattern used for duplicate categories in Week 4.
- **Actual vs. planned comparison** (FR-12) — each budget row shows actual
  spending (the sum of `Expense` records in that category and period),
  the limit, and a progress bar.
- **Over-budget / projected-to-exceed notification** (FR-13) — a status
  badge on each budget:
  - **Over budget** (red) - actual spending has already passed the limit.
  - **Projected to exceed** (yellow) - still under the limit, but only
    because the period isn't finished yet: if spending continues at the
    same daily rate seen so far, the projected total by the end of the
    period would exceed the limit.
  - **On track** (green) - neither of the above.

## Projection logic

`BudgetService.BuildStatus` only projects for a period currently in
progress (`today` falls on-or-after `PeriodStart` and strictly before
`PeriodEnd`). It takes the actual amount spent so far, divides by the
number of days elapsed in the period to get a daily rate, and multiplies
that by the total number of days in the period:

```
projected = (actualSpent / elapsedDays) * totalDays
```

Budgets whose period hasn't started yet, or has already ended, skip this
calculation entirely - a finished period is judged purely on its final
actual-vs-limit numbers (so a completed budget that stayed under its limit
correctly shows "On track," never a stale "Projected to exceed").

This is a simple, self-contained run-rate projection scoped to a single
budget. It's intentionally not the full financial planning algorithm
(prioritizing obligations, flagging shortfalls across the whole budget,
etc.) - that's Week 8's milestone, which can build on this same actual/
limit/projection data per category.

## How this was tested

Same isolated-database Playwright approach as Weeks 4 and 5. Rather than
just clicking through CRUD, the test set up four budgets with hand-picked
numbers chosen to land in each state:

- A category with $80 actual against a $50 limit -> confirmed **Over
  budget**.
- A category with $150 actual against a $300 limit, 12 of 31 days into the
  period -> run rate projects to $387.50, so confirmed **Projected to
  exceed** even though actual spending hadn't passed the limit yet.
- A category with $50 actual against a $1000 limit -> confirmed **On
  track**.
- A category with $50 actual against a $200 limit in a period that had
  already ended -> confirmed **On track** with no stale "projected"
  status, verifying completed periods don't get run-rate projected.

Also verified: duplicate (category, period) rejected with a friendly
message, editing a budget's limit recalculates its status, and delete
removes the budget without affecting the underlying category. Run twice
for stability; both runs passed identically.

## Week 6 Deliverables (this milestone)

- [x] CRUD for budget categories' spending limits over a period (FR-11)
- [x] Actual-vs-planned spending comparison (FR-12)
- [x] Over-budget and projected-to-exceed notifications (FR-13)
- [x] Verified end-to-end, including the comparison and projection math
      with hand-calculated expected values, via an automated browser test
      against an isolated database
