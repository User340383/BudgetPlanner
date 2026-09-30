# Budget Planner — Income & Expense Management (Week 4)

## What's implemented

- **Categories** (`/categories`, FR-05) — CRUD for user-defined categories.
  Every new account is seeded with seven starting categories (Housing,
  Utilities, Groceries, Transportation, Insurance, Entertainment, Other) at
  registration, which the user can rename, delete, or add to freely. A
  category still referenced by an expense can't be deleted (the Week 2 FK
  `Restrict` behavior); the UI catches that and shows a friendly message
  instead of an error page.
- **Income** (`/income`, FR-03, FR-06) — CRUD for income records: amount,
  date, recurring flag, optional description.
- **Expenses** (`/expenses`, FR-03, FR-04, FR-05, FR-06) — CRUD for expense
  records: amount, date, category (dropdown, scoped to the user's own
  categories), recurring flag, essential flag (used by the Week 8 planning
  engine to prioritize required spending), optional description.
- **Period totals** (FR-07) — both the Income and Expenses pages have a
  From/To date filter (defaulting to the current month) with a live total
  for that period.

All reads/writes are scoped to the signed-in user's `Id` (FR-02, NFR-05) via
`Services/{Category,Income,Expense}Service.cs`, which the pages call instead
of touching `ApplicationDbContext` directly - keeping the same
presentation/application/data-layer separation described in the Week 2
architecture doc (NFR-06).

## A real bug caught by testing, and the fix

Deleting a category that was in use crashed the user's session (unhandled
circuit exception) instead of showing the friendly "can't delete" message,
even though the database has a `Restrict` foreign key specifically to
prevent this. Root cause: `ApplicationDbContext` was registered with
`AddDbContext`, which in a Blazor Server app is scoped to the entire
**circuit** (the whole browser session), not to each request like in
traditional ASP.NET Core apps. That means entities loaded on one page (e.g.
an Expense with its Category, loaded while viewing `/expenses`) stayed
tracked in memory when the user later navigated to `/categories` and tried
to delete that same category - and EF Core's in-memory change tracker
rejected the delete before the request ever reached the database, where the
`Restrict` constraint would have failed gracefully instead.

The fix: `Program.cs` now registers `AddDbContextFactory<ApplicationDbContext>`
instead of `AddDbContext` directly. `CategoryService`, `IncomeService`, and
`ExpenseService` each create a fresh, short-lived `ApplicationDbContext` per
method call via `IDbContextFactory<T>.CreateDbContextAsync()`, so no stale
tracked entities carry over between pages. (Identity's stores still get a
working scoped `ApplicationDbContext` automatically - `AddDbContextFactory`
registers that too, sourced from the same factory.) This is the
Microsoft-documented pattern for using EF Core safely in Blazor Server.

## How this was tested

Curl can exercise static-SSR pages (as used for Week 3's auth flows) but
can't drive a real Blazor Server interactive circuit - clicks, SignalR
round-trips, and client-side form state. All of the CRUD pages here use
`@rendermode InteractiveServer` for a normal SPA-like editing experience, so
testing them required a real browser. A Playwright script drove an actual
Chromium instance against an isolated SQLite database (never the project's
own `budgetplanner.db`) to register a user, exercise every CRUD path,
duplicate-category rejection, and the category-delete-in-use protection,
repeated across multiple runs for stability. That's how the DbContext
lifetime bug above was actually caught - it didn't reproduce until the test
navigated between pages the way a real multi-page session would.

## Week 4 Deliverables (this milestone)

- [x] CRUD for income and expenses (FR-03, FR-04)
- [x] Categories, with user-defined and system-seeded starting options (FR-05)
- [x] Recurring vs. one-time flag on both income and expenses (FR-06)
- [x] Period totals for income and expenses (FR-07)
- [x] All data scoped to the authenticated user (FR-02, NFR-05)
- [x] Verified end-to-end with an automated browser test against an isolated
      database; the DbContext-lifetime bug above was found and fixed as a
      result
