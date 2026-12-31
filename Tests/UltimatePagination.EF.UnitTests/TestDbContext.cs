using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace UltimatePagination.EF.UnitTests;

internal sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();

    public static TestDbContext Create(SqliteConnection connection, QueryRecorder queryRecorder)
    {
        var builder =
            new DbContextOptionsBuilder<TestDbContext>()
                .UseSqlite(connection)
                .AddInterceptors(queryRecorder);

        return new TestDbContext(builder.Options);
    }
}

internal sealed record Student(int Id, string Name);

/// <summary>
/// Records the SQL of the queries.
/// </summary>
internal sealed class QueryRecorder : DbCommandInterceptor
{
    public List<string> Queries { get; } = [];

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        Queries.Add(command.CommandText);

        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Queries.Add(command.CommandText);

        return ValueTask.FromResult(result);
    }
}
