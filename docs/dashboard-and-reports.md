# Budget Planner — Dashboard & Reports (Week 11)

## What's implemented

The home page (`/`) is now the application's dashboard - a single-page
summary of the user's financial situation for a selected period (FR-24,
FR-26), replacing the Week 1 placeholder welcome text.

- **KPI row** - Income, Expenses, and Net for the period as stat tiles, Net
  colored and labeled ("On track" / "Spending more than you earn") rather
  than color alone.
- **Spending by Category** - a ranked horizontal bar chart (FR-25),
  highest-spending category first, one hue, with a "View as table" toggle
  that swaps to a plain HTML table showing the same numbers - the
  accessibility twin every chart needs.
- **Budget Status** and **Savings Goals** - condensed meter lists reusing
  the exact status logic already built and tested in Weeks 6 and 7
  (over-budget / projected-to-exceed / on-track; reached / overdue / in
  progress), each with a text status label alongside the color, never
  color alone.
- **Upcoming Bills** - bills due in the next 14 days, reusing Week 5's
  `RecurringBillService.GetUpcomingAsync`.
- A link to the full `/plan` page for the complete recommended plan.

Changing the From/To period re-renders every section against the same
slice, so the numbers always agree with each other (FR-26).

## Following the dataviz skill

This was the project's first actual chart, so the skill's procedure was
followed in order rather than picking a chart type by feel:

1. **Form before color.** A handful of headline numbers (income/expenses/
   net) is a KPI row of stat tiles, not a 2-bar chart. Spending broken into
   categories, read at a glance and ranked, is "ranked horizontal bars,"
   not a pie or donut - the skill's `choosing-a-form.md` is explicit that a
   donut request is usually a part-to-whole request better served by
   ranked bars. A ratio against a limit (budget spent / limit, goal saved /
   target) is a **meter**, one per named row - exactly the shape "Budget
   Status" and "Savings Goals" needed.
2. **The documented default palette was used unchanged** (one categorical
   hue - blue - for the ranked bars; the fixed status scale for meters) and
   **validated with the script anyway**, not trusted by inspection: both
   light and dark mode pass all five checks (worst adjacent CVD ΔE 9.1
   light / 8.4 dark, well above the ≥8 target).
3. **Mark specs were followed**: bars capped under 24px thick with a 4px
   rounded data-end and square baseline edge, direct labels instead of
   flooding every point, text kept in text-ink tokens rather than the
   series color.
4. **Status text contrast was checked, not assumed.** The documented
   `status-good` fill (`#0ca30c`) is only 3.27:1 on the light surface -
   fine for a large stat-tile number, but a hard WCAG fail for a small
   12px status label. Palette.md actually documents a separate
   small-text-safe "success text" token (`#006300`) for exactly this
   case; the dashboard's CSS uses fill-contrast tokens for large text and
   text-safe tokens for small labels, verified with the validator's own
   `contrast()` helper rather than eyeballed.
5. **Dark mode is its own selected pass, not an automatic flip** - and
   rendering it (not just reasoning about the CSS) caught a real bug: card
   headings and empty-state placeholder text ("No budgets cover this
   period.") used Bootstrap's default heading color and `.text-muted`
   utility class, both calibrated for a light page background. On the
   dashboard's own dark card surface they went nearly invisible. Fixed by
   giving `.dash-card` an explicit `color: var(--text-primary)` and
   replacing `.text-muted` with a theme-aware `.dash-muted` class, both
   tied to the same light/dark custom properties as everything else.

## How this was tested

Seeded a scenario with three expense categories at different amounts to
verify both the ranking and the proportional bar widths independently
(Housing $1,000 → 100% width, Entertainment $200 → exactly 20%, read from
the rendered `style="width"` attribute, not just the displayed numbers), a
budget and a savings goal to confirm the dashboard's meters agree with the
already-tested Week 6/7 status logic, and two bills - one 5 days out, one
~3 months out - to confirm the upcoming list's 14-day window is actually
enforced in both directions. Also rendered the page under emulated dark
mode specifically to catch contrast regressions a code read wouldn't show
- which is how the heading/muted-text bug above was actually found, not
from reasoning about the CSS. Checked for horizontal overflow. Ran twice
for stability; both runs passed identically.

## Week 11 Deliverables (this milestone)

- [x] Main dashboard summarizing income, expenses, budgets, savings
      progress, and upcoming obligations (FR-24)
- [x] Appropriate visualizations per the dataviz skill's form-selection
      method: KPI stat tiles, a ranked bar chart, and meter lists, each
      matched to its data's actual job rather than a generic chart type
      (FR-25)
- [x] Reviewable by period, with every section scoped to the same
      selected date range (FR-26)
- [x] Palette validated programmatically (not eyeballed) in both light and
      dark mode; a real dark-mode contrast bug was found and fixed by
      actually rendering the page, not just reading the CSS
- [x] Verified end-to-end, including exact proportional bar widths and the
      upcoming-bills date boundary, via an automated browser test against
      an isolated database
