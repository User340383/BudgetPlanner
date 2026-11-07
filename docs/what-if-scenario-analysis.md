# Budget Planner — What-If Scenario Analysis (Week 10)

## What's implemented

A `/what-if` page lets a user create named hypothetical scenarios and
compare the resulting plan against their current, real plan, side by side.

- **Scenarios without touching real data** (FR-21) — the `FinancialScenario`
  entity (defined back in Week 1/2 but unused until now) gained two fields:
  `IncomeAdjustment` and `ExpenseAdjustment`, a hypothetical dollar delta
  ("+500 for a raise," "+150 for a new required expense"). Creating,
  editing, or deleting a scenario only ever touches the `FinancialScenarios`
  table - no `Income`, `Expense`, `RecurringBill`, or any other real record
  is read for writing or modified.
- **Recalculating the plan with scenario changes** (FR-22) —
  `PlanningService.GeneratePlanAsync` gained two optional parameters,
  `incomeAdjustment` and `expenseAdjustment`, applied to the real computed
  available-income and required-expense figures *before* the rest of the
  algorithm runs. Every existing rule - prioritizing required obligations,
  allocating savings goals by priority, scaling budgets, detecting
  shortfalls and conflicting goals - applies identically to a scenario plan
  as to a real one, because it's the exact same method and the exact same
  code path. A scenario doesn't get its own simplified or parallel
  calculation that could drift out of sync with the real engine.
- **Comparing scenario vs. current** (FR-23) — selecting a scenario and a
  period generates both plans (one with zero adjustment, one with the
  scenario's) and shows them in two columns: available income, required
  expenses, remaining after required, savings and budget allocation
  totals, and each plan's own warnings list independently - so a shortfall
  introduced only by the hypothetical change is visible without being
  confused for a problem with the user's actual finances.

## Why this reuses the engine instead of writing a second one

A tempting alternative would be a separate "scenario calculation" path that
mimics the real planning algorithm. That risks the two drifting apart over
time - a bug fix or rule change to the real engine (like Week 9's
conflicting-goals warning) would need to be duplicated into the scenario
path to still apply there. Instead, a scenario is just a perturbation of
the real engine's *inputs* (available income, total required expenses) fed
through the unmodified `GeneratePlanAsync`. The "current" column and the
"scenario" column in the comparison are produced by the same function call
with different adjustment arguments - there is exactly one implementation
of the planning algorithm in the whole application.

## How this was tested

Seeded a straightforward baseline ($2,000 income, a $1,800/month required
bill → $200 remaining) and created two scenarios with opposite effects:

- **"Raise"** (+$500 income): confirmed the comparison showed Available
  income as $2,000 (current) vs. $2,500 (scenario) and Remaining after
  required as $200 vs. $700 - exact arithmetic, not just "some other
  number."
- **"New car payment"** (+$500 required expense): confirmed the current
  plan stayed at $200 remaining (unaffected), while the scenario column
  showed -$300 and the scenario's own warning list (not the current plan's)
  included the income-shortfall message - proving a scenario can introduce
  a problem that doesn't exist in reality without the UI conflating the
  two.
- Confirmed the real Income and Bill records were unchanged after creating
  and comparing both scenarios.
- Confirmed editing and deleting a scenario both work correctly.

Run twice for stability; both runs passed identically.

## Week 10 Deliverables (this milestone)

- [x] Hypothetical scenarios created and stored without modifying real
      financial data (FR-21)
- [x] The financial plan recalculates based on a scenario's changes,
      using the same engine and rules as the real plan (FR-22)
- [x] Scenario results compared against the current plan side by side,
      including each plan's own independent warnings (FR-23)
- [x] Verified end-to-end with hand-calculated expected values for both an
      income-increase and an expense-increase scenario, via an automated
      browser test against an isolated database
