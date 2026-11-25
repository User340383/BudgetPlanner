# Budget Planner — Finalization & Presentation (Week 13)

## What's implemented

Week 13 is the final milestone: "Complete documentation, polish the user
interface, prepare demonstration data, finalize the project, and prepare the
presentation and demonstration." Unlike prior weeks this isn't a single
feature — it's three concrete deliverables that make the finished project
easy for someone else to pick up, run, and watch demoed.

- **A root `README.md`.** The project had 12 weeks of design docs under
  `docs/` but nothing at the repository root tying them together for someone
  landing on the GitHub page cold. It now covers what the app is, the tech
  stack, how to clone/build/run it, how to run both test suites, the project
  structure, and a table linking every weekly doc to its milestone.
- **Demonstration data.** A new `DemoDataSeederService` seeds a realistic,
  deliberately varied financial scenario for the signed-in account — a
  recurring paycheck, essential and discretionary expenses across several
  categories, four recurring bills (two due inside the dashboard's default
  14-day window, two outside it), three budgets in three different statuses
  (on track, close to the limit, and over), two savings goals with enough
  contribution history to produce a real projected completion date, and two
  contrasting what-if scenarios (a raise vs. a new required expense). It
  reuses every existing service's own `AddAsync` rather than writing to the
  database directly, so seeded data is validated and scoped exactly like
  anything a real user enters. The dashboard (`Home.razor`) shows a **Load
  sample data** button whenever the signed-in account has no financial data
  at all, and disappears once there's something to show.
- **A slide deck** for the final presentation and demonstration, covering the
  problem, system design, the 13-week development process, major
  functionality (with the Planning Engine as the centerpiece, including the
  real Week 8 test scenario), testing/quality, a demo walkthrough agenda, and
  a reflection section.

## Why these three

The milestone text bundles several different kinds of work — documentation,
UI polish, demo data, and presentation prep. Of those, a root README and
working demonstration data are the two that make the biggest difference to
anyone (grader, instructor, or future-you) opening the repository or running
the app for the first time, and the slide deck is the one explicitly meant
for the live presentation itself. A dedicated UI polish pass was intentionally
left out of this week's scope — the per-page validation and error-handling
pass already done in Week 12 covered the most concrete, found-by-reading-the-
code issues.

## How this was tested

- The demo data seeder was run against an isolated scratch database (never
  the real `budgetplanner.db`) through a real browser: registered a fresh
  account, confirmed the **Load sample data** button only appears on an empty
  account and disappears after seeding, then checked every page it touches —
  Income, Bills, Budgets, Savings Goals, the generated Plan, and the What-If
  comparison — for the exact records the seeder creates.
- The first attempt anchored all four recurring bills in the past, so their
  *next* projected occurrence landed outside the dashboard's default 14-day
  upcoming-bills window and the widget rendered empty right after seeding —
  caught by actually looking at the rendered dashboard, not by reading the
  seeding code. Fixed by anchoring two of the four bills so their next due
  date falls inside that window.
- Every README link to a `docs/*.md` file (and the course specification
  docx) was checked against the actual filesystem rather than assumed
  correct.
- `dotnet build` and `dotnet test` (55/55) both pass after these changes.

## Week 13 Deliverables (this milestone)

- [x] Documentation completed: a root `README.md` linking the architecture,
      setup/run/test instructions, and every weekly design doc
- [x] Demonstration data: a one-click, realistic seed scenario covering every
      page of the application, verified live rather than assumed
- [x] Presentation and demonstration materials prepared: a slide deck
      covering the problem, design, process, functionality, and a demo
      walkthrough agenda
- [x] Project finalized: clean build, 55/55 tests passing, no outstanding
      scratch files or stray databases left in the repository
