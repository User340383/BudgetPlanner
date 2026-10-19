# Budget Planner — Savings & Financial Goals (Week 7)

## What's implemented

- **Savings goals CRUD** (`/savings-goals`, FR-14) — create/view/edit/delete
  goals: name, target amount, deadline, and a priority (lower number = higher
  priority, used later by the Week 8 planning engine when multiple goals
  compete for limited funds).
- **Contributions** — rather than a single editable "current amount" field,
  each goal has a history of dated contribution records. The amount saved
  toward a goal is always the sum of its contributions, shown with a
  progress bar. This matches the milestone's explicit call-out of
  "contributions" as a feature, not just a progress number, and it's what
  makes a real projection possible (see below). Selecting a goal's
  "Contributions" button opens a panel to log or delete individual
  contributions.
- **Projected completion date** (FR-16) — computed from the contribution
  history's actual pace: `(amount saved so far / days since the earliest
  contribution) = daily rate`, then `(amount remaining / daily rate) = days
  needed`, projected forward from today. A goal with no contributions yet
  shows "Not enough history yet" instead of guessing; a completed goal shows
  "Reached" instead of a stale projected date.
- **Status** — a goal is **Goal reached** once contributions meet the
  target, **Overdue** if the deadline has passed without reaching it, or
  **In progress** otherwise.

## Why this replaced the Week 2 `CurrentAmount` field

The original `SavingsGoal.CurrentAmount` from Week 2 was a single mutable
number the data design anticipated but didn't yet have a mechanism for
updating correctly or projecting from. A bare running total can't answer
"projected completion date based on current contributions" (FR-16) - there's
no rate to project without knowing *when* money was added, only *how much*.
Adding a `SavingsContribution` entity (date + amount, FK to the goal, cascade
delete) replaces that field entirely; `CurrentAmount` is now always derived
by summing contributions, so it can never drift out of sync with what was
actually logged. This required a new migration
(`AddSavingsContributions`), applied the same way as every prior week's
schema change.

## How this was tested

Same isolated-database Playwright approach as Weeks 4-6. The key risk here
wasn't CRUD - it was the projection math - so the test drove it with
numbers chosen to make the correct answer easy to verify independently: a
goal with a single $200 contribution logged 10 days ago against a $1,000
target. That's a $20/day rate, $800 remaining, so 40 more days needed. The
test computed that expected date itself (in JavaScript, independently of
the app's C#) and asserted the UI showed that exact date. It also verified
a goal with zero contributions shows no projection, a goal whose
contributions meet its target shows "Reached" instead of a stale date and
100% progress, a goal already past its deadline with no progress shows
Overdue, deleting a contribution correctly recalculates the saved total,
and deleting a goal cascades to its contributions without error. Run twice
for stability; both runs passed identically.

## Week 7 Deliverables (this milestone)

- [x] Savings goals with target amounts, deadlines, and priority (FR-14)
- [x] Contribution tracking and progress toward each goal (FR-15)
- [x] Projected completion date calculated from actual contribution pace
      (FR-16)
- [x] Verified end-to-end, including independently-computed projection
      math, via an automated browser test against an isolated database
