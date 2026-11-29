using ClinicSpace.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Infrastructure.Tests.TestSupport;

/// <summary>
/// A real <see cref="AppDbContext"/> backed by an in-memory SQLite database.
/// The connection stays open for the lifetime of the instance; closing it discards the database.
/// Every context gets the <see cref="AuditInterceptor"/>, as it does in the app.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AuditInterceptor _auditInterceptor;

    /// <param name="timeProvider">The clock for audit timestamps; defaults to the system clock.</param>
    public SqliteTestDatabase(TimeProvider? timeProvider = null)
    {
        _auditInterceptor = new AuditInterceptor(timeProvider ?? TimeProvider.System);
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(_auditInterceptor)
            .Options);

    public void Dispose() => _connection.Dispose();
}
