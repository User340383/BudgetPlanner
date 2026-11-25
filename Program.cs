using BudgetPlanner.Components;
using BudgetPlanner.Components.Account;
using BudgetPlanner.Data;
using BudgetPlanner.Models;
using BudgetPlanner.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

// All financial data is single-user-scoped (FR-02, NFR-05), so require an authenticated
// user for every page by default; Login/Register/Lockout opt back out with [AllowAnonymous].
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Blazor Server's DI scope lives for the whole circuit (the entire user session), not per
// request/page - so a single injected ApplicationDbContext would accumulate tracked entities
// across every page a user visits. AddDbContextFactory also registers a scoped
// ApplicationDbContext sourced from the factory (used by Identity's stores below); the app's
// own services instead inject IDbContextFactory directly to get a fresh, short-lived context
// per operation.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// Injected rather than called directly as DateTime.Today/.Now, so BudgetService and
// SavingsGoalService's date-dependent logic (projections, overdue checks) can be tested against
// a fixed date instead of whatever day the test happens to run on.
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<IncomeService>();
builder.Services.AddScoped<ExpenseService>();
builder.Services.AddScoped<RecurringBillService>();
builder.Services.AddScoped<BudgetService>();
builder.Services.AddScoped<SavingsGoalService>();
builder.Services.AddScoped<PlanningService>();
builder.Services.AddScoped<FinancialScenarioService>();
builder.Services.AddScoped<DemoDataSeederService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Static assets (CSS/JS/images) have no [Authorize]/[AllowAnonymous] metadata of their
// own, so the global FallbackPolicy above would otherwise redirect every CSS/JS request
// to the login page too - explicitly exempt them.
app.MapStaticAssets().AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

app.Run();
