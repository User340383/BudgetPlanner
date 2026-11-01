# Budget Planner — Plan Modification & Constraint Handling (Week 9)

## What's implemented

Week 8 built the recommended plan itself (FR-17-20). This week makes that
plan **editable** and strengthens the constraint messaging, without
introducing any new persisted data - the `/plan` page still computes
everything fresh on every request, consistent with the spec's Data Design
notes about not storing planning results as permanent records.

- **Modify generated plans** - every savings-goal and budget-category
  allocation on the Plan page is now a live input instead of plain text.
  Type a different amount, click "Apply adjustments," and the whole plan
  recomputes around that change: later allocations in priority order see
  less (or more) left in the pool, the "remaining" totals update, and a
  budget category that could only partially be funded before might now be
  fully covered if a savings goal was dialed back. "Reset to recommended"
  discards every adjustment and regenerates the engine's own numbers.
- **Conflicting financial goals** - a new summary warning fires whenever
  the user's active goals collectively need more this period than is
  actually available (independent of priority ordering), naming the
  combined shortfall up front: *"Your active savings goals need a combined
  $X this period, but only $Y is available... these goals are competing for
  limited funds."* This sits alongside the existing per-goal shortfall
  messages from Week 8, which still name which specific goal came up
  short.
- **Validation on manual adjustments** - if the user's edited amounts add
  up to more than what's actually available (for savings or for budgets
  separately), a specific warning reports the total and by how much it's
  over, rather than silently producing a plan whose numbers don't add up.

## Why overrides needed care

The natural-looking implementation - bind every "Amount" input straight to
a dictionary pre-filled with each item's recommended value, then always
send that whole dictionary as "overrides" - has a real bug: every row
would look user-adjusted the instant "Apply adjustments" was clicked, even
rows nobody touched, because their pre-filled value happens to equal the
recommendation. That would wrongly suppress their individual shortfall
warnings (which only fire for *non*-overridden allocations) and mislabel
untouched rows as "Adjusted" in the UI.

The fix: a `HashSet<int>` of goal/budget ids the user has actually typed
into, tracked via an explicit `@onchange` handler rather than inferring
"touched" from the input's current value. Only ids in that set are sent as
overrides to `PlanningService.GeneratePlanAsync`; everything else is left
for the engine to compute normally. The set is cleared on "Reset to
recommended" and whenever the period itself changes.

## How this was tested

Reused the Week 8 scenario (Vacation Fund priority 1 needing $666.67,
New Car priority 2 needing $20,000, combined need far beyond the $1,800
available) and added the modification-specific checks: confirmed the new
conflicting-goals warning names the correct combined total ($20,666.67);
confirmed no row shows "Adjusted" before any edit; edited only New Car's
amount down to $0.00, applied, and confirmed only New Car (not Vacation
Fund) was marked Adjusted, the savings total dropped to exactly $666.67,
and - critically - the freed-up funds correctly flowed downstream so the
previously-scaled-down Groceries budget became fully funded; set New Car
to an absurdly large number and confirmed the over-allocation warning
appeared; and confirmed "Reset to recommended" cleared the Adjusted badge
and restored the input to its original recommended value, read directly
via the input's value rather than page text (an input's value doesn't
appear in `textContent`, a lesson from testing an inline-edit field back in
Week 6). Run twice for stability; both runs passed identically.

## Two follow-up fixes made during review

**Recurring income and expenses now actually recur.** `Income.IsRecurring`
and `Expense.IsRecurring` were stored and displayed but never read by any
calculation - a paycheck logged once as "recurring" still only counted
toward the exact month it was dated, which is what produced the "Plan says
$0 income even though I have $10k entered" report that prompted this fix.
Both models now have an optional `Frequency` (shown only when Recurring is
checked), and their `Date` acts as an anchor occurrence the same way
`RecurringBill.DueDate` already did - projected forward into whatever
period is being queried via a `RecurrencePattern` helper extracted from
`RecurringBillService` so all three (bills, income, expenses) share the
exact same date math instead of three copies of it. A new migration
(`AddRecurrenceFrequencyToIncomeAndExpense`) adds the column; existing
rows get `Frequency = NULL`, no data loss. Verified with a recurring
paycheck anchored two months in the past correctly appearing in both the
Income page's and the Plan page's totals for later periods, a one-time
entry correctly *not* leaking into other periods, and unchecking Recurring
correctly stopping the projection.

**The Plan page's editable Amount fields now step by $1, not $0.01.** The
up/down spinner arrows were using `step="0.01"`, so each click moved the
value by a cent instead of a dollar. Changed to `step="1"`; typing an exact
cent amount by hand still works fine either way.

## Week 9 Deliverables (this milestone)

- [x] Users can modify the generated plan's allocations directly
- [x] The plan recalculates downstream totals and warnings around manual
      adjustments
- [x] Conflicting financial goals (combined need exceeds what's available)
      are flagged with a specific summary warning
- [x] Manual adjustments that don't add up to the available funds are
      validated and flagged
- [x] Verified end-to-end, including that adjustments stay isolated to the
      touched items and correctly cascade downstream, via an automated
      browser test against an isolated database
