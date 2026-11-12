using BudgetPlanner.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BudgetPlanner.Tests.TestSupport;

// Gives each test its own isolated, real SQLite database (in-memory, never the project's own
// budgetplanner.db) rather than a mocked DbContext - so tests exercise the actual constraints,
// indexes, and decimal precision configured in ApplicationDbContext, not an approximation of
// them. The connection must stay open for the test's lifetime; SQLite's in-memory database is
// destroyed the moment its one connection closes.
public sealed class TestDbContextFactory : IDbContextFactory<ApplicationDbContext>, IDisposable
{
    private readonly SqliteConnection connection;
    private readonly DbContextOptions<ApplicationDbContext> options;

    public TestDbContextFactory()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
    }

    public ApplicationDbContext CreateDbContext() => new(options);

    public void Dispose() => connection.Dispose();
}
