# Budget Planner — Financial Planning Engine (Week 8)

## What's implemented

A recommended monthly plan (`/plan`, FR-17) assembled from everything built
in Weeks 4-7 - income, recurring bills, essential expenses, budgets, and
savings goals - without introducing any new persisted data. The spec's Data
Design section is explicit that planning results are generated from stored
financial data rather than stored as permanent records themselves, so
`PlanningService.GeneratePlanAsync` is a pure read/compute operation:
nothing it produces is written to the database. Editing any underlying data
and clicking "Generate plan" again (or just revisiting the page) always
reflects the current numbers - that's FR-20 (regeneration after edits)
satisfied by simply not caching anything.

The algorithm follows the spec's Section 12 steps in order:

1. **Available income** - the sum of `Income` records dated within the
   selected period (reusing `IncomeService.GetTotalAsync`, already built in
   Week 4).
2. **Required obligations** (FR-18: required before discretionary) -
   recurring bills due in the period (`RecurringBillService
   .GetTotalDueInPeriodAsync`, Week 5's occurrence math) plus expenses
   already marked essential (`ExpenseService.GetTotalAsync(..., isEssential:
   true)`, a new overload added this week). Non-essential expenses are
   deliberately excluded here - they're discretionary spending the plan
   advises on, not a fixed cost to subtract first.
3. **Remaining after required** - available income minus step 2. If
   negative, that's an income shortfall (FR-19) and everything downstream
   has nothing left to work with.
4. **Savings goals**, highest priority first (lowest `Priority` number).
   Each goal's "need" for the period is `(target - current) / months until
   deadline` - the monthly contribution required to finish on time. Funds
   are handed out in priority order until they run out; a goal that
   couldn't get its full need is flagged as a shortfall by name (FR-19).
5. **Discretionary budgets** - whatever's left after savings is matched
   against the budgets covering the period. If there's enough to cover
   every limit, each gets its full amount; if not, every budget is scaled
   down by the same proportion (shown as a percentage in the warning)
   rather than fully funding some categories while zeroing others.
6. Any amount left after all of that is reported as genuinely unallocated -
   free to spend or put toward something else.

Every shortfall found along the way (income, individual goals, overall
budget coverage) is collected into a warnings list shown at the top of the
page; a plan with no warnings shows a plain confirmation instead.

## How this was tested

This is the most consequential calculation in the app, so it was tested
with a scenario built specifically to exercise every branch, using numbers
chosen so the correct answer could be verified independently rather than
just eyeballed:

- $3,000 income, a $1,000/month rent bill, a $200 essential expense, and a
  **$50 non-essential expense** - confirmed required totaled exactly
  $1,200.00 (bill + essential only), proving the non-essential expense was
  correctly excluded rather than silently counted as required.
- Two savings goals: "Vacation Fund" (priority 1, needing $666.67 this
  period) and "New Car" (priority 2, needing $20,000 this period, far more
  than was available). Confirmed Vacation Fund was fully funded with no
  shortfall flag, and New Car received exactly the $1,133.33 left over and
  was flagged - priority ordering working as intended, not just "first
  goal created wins."
- A $400 Groceries budget with zero funds left by that point - confirmed it
  was scaled to exactly $0.00 and flagged, and that the warning named the
  0% coverage.
- A second, independent scenario with ample income and no obligations at
  all - confirmed the plan shows the plain "fully covers" message instead
  of a warning banner, verifying that path too (the first scenario only
  exercises the warning path).

Run twice for stability; both runs passed identically with every dollar
amount matching the hand-calculated expectation exactly.

## Week 8 Deliverables (this milestone)

- [x] Recommended monthly plan generated from income, bills, essential
      expenses, budgets, and savings goals (FR-17)
- [x] Required obligations prioritized before discretionary allocation
      (FR-18)
- [x] Income, savings-goal, and budget shortfalls identified and named
      individually (FR-19)
- [x] Plan regenerates from current data with no caching to go stale
      (FR-20)
- [x] Verified end-to-end with hand-calculated expected values across both
      a multi-shortfall scenario and a no-shortfall scenario, via an
      automated browser test against an isolated database
