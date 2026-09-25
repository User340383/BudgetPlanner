# Budget Planner — User Accounts & Financial Profiles (Week 3)

## Approach

Authentication is built on **ASP.NET Core Identity** rather than a hand-rolled
login system. Identity owns password hashing, account lockout, and the sign-in
cookie, which keeps that security-sensitive code out of application-specific
hands (NFR-05) and off a capstone team's maintenance burden (NFR-06).

`ApplicationUser` (`Models/ApplicationUser.cs`) replaces the plain `User` entity
from Week 1/2 and extends `IdentityUser<int>` — an `int` primary key was chosen
(over Identity's default `string`/GUID key) specifically so the existing
`UserId` foreign keys on `Category`, `Income`, `Expense`, `RecurringBill`,
`Budget`, `SavingsGoal`, and `FinancialScenario` from the Week 2 schema didn't
need to change. `ApplicationUser` adds one domain-specific property,
`DisplayName`, plus the navigation collections back to each owned entity type.

`ApplicationDbContext` now extends `IdentityUserContext<ApplicationUser, int>`
(the roles-free Identity base class — this is a single-user tool per the
specification's Scope section, so `AspNetRoles`/`AspNetUserRoles` tables would
be unused overhead) instead of plain `DbContext`. `OnModelCreating` calls
`base.OnModelCreating()` first so Identity configures its own tables, then adds
the existing Week 2 constraint configuration on top.

## What's implemented

- **Registration** (`/Account/Register`) — display name, email, and password;
  creates the `ApplicationUser` row and signs the user in immediately.
- **Login** (`/Account/Login`) — email/password with a "remember me" option.
  Failed attempts count toward Identity's account lockout (5 attempts by
  default), redirecting to `/Account/Lockout` when triggered.
- **Logout** — a POST endpoint (`Components/Account/IdentityComponentsEndpointRouteBuilderExtensions.cs`)
  that clears the auth cookie.
- **Profile** (`/profile`) — an authenticated page where a user can view their
  email and edit their display name, backed by `UserManager<ApplicationUser>`.
  This is the "basic financial profile" — per the specification's Data Design
  section, the user account itself is the root of a user's financial profile;
  there's no separate profile entity beyond `ApplicationUser`.
- **Route protection** — `Program.cs` sets a global authorization
  `FallbackPolicy` requiring an authenticated user for every page by default
  (FR-02: all financial data must be scoped to its owning user). Only the
  account pages (`Login`, `Register`, `Lockout`) and the generic `Error`/`NotFound`
  pages opt out with `[AllowAnonymous]`. `Components/Routes.razor` uses
  `AuthorizeRouteView` so an unauthenticated visitor to any other route is
  redirected to `/Account/Login?returnUrl=...` rather than seeing a blank or
  broken page.
- **Foundational per-user data access** — `UserManager<ApplicationUser>` and
  `SignInManager<ApplicationUser>` (both backed by `ApplicationDbContext`)
  provide the create/read/update operations for account data referenced by the
  milestone description; every future week's CRUD pages (Income, Expense, Bills,
  etc.) will scope their EF Core queries by the authenticated user's `Id`.

## Deliberately out of scope for Week 3

- **Email confirmation, password-reset emails, external logins, 2FA, passkeys.**
  The specification's Constraints section rules out dependencies on external
  services; sending real email would require an SMTP/email provider integration
  that doesn't fit a single-user capstone tool. `RequireConfirmedAccount` is
  `false`, and accounts sign in immediately after registration.
- **Roles/permissions.** The system is explicitly single-user (Scope section);
  there's no concept of an admin or multiple account types to authorize between.

## Data Access Layer Changes

- New package: `Microsoft.AspNetCore.Identity.EntityFrameworkCore`.
- New migration `AddIdentity` (on top of Week 2's `InitialCreate`) drops the old
  `Users` table and creates the Identity tables (`AspNetUsers`,
  `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`), then re-points
  every `UserId` foreign key at `AspNetUsers`.

To recreate the database from a clean checkout (unchanged from Week 2):

```
dotnet tool restore
dotnet ef database update
```

## Week 3 Deliverables (this milestone)

- [x] User registration and login implemented (FR-01) via ASP.NET Core Identity
- [x] All financial data routes scoped to the authenticated user by default
      (FR-02, NFR-05) via a global authorization fallback policy
- [x] Basic financial profile page (view/edit display name)
- [x] Foundational database operations for user-specific data
      (`UserManager`/`SignInManager` backed by `ApplicationDbContext`)
- [x] Manually verified end-to-end: register → authenticated access →
      profile update → logout → access blocked again; invalid login rejected
