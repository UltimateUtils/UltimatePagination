using Microsoft.Data.Sqlite;
using UltimatePagination.Abstraction;

namespace UltimatePagination.EF.UnitTests;

/// <summary>
/// Runs the tests on a real database (SQLite in memory) with five students.
/// </summary>
public abstract class PaginationTestsBase
{
    private SqliteConnection _connection = null!;

    private QueryRecorder _queryRecorder = null!;

    private protected TestDbContext Db { get; private set; } = null!;

    /// <summary>
    /// SQL of the queries that the test has run
    /// </summary>
    protected List<string> Queries => _queryRecorder.Queries;

    /// <summary>
    /// Number of data readers that are currently open
    /// </summary>
    protected int OpenReaderCount => _queryRecorder.OpenReaderCount;

    [SetUp]
    public void SetUp()
    {
        // The database lives as long as the connection is open.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _queryRecorder = new QueryRecorder();
        Db = TestDbContext.Create(_connection, _queryRecorder);
        Db.Database.EnsureCreated();

        // The order of the names differs from that of the IDs.
        Db.Students
            .AddRange(
                new Student(1, "c"),
                new Student(2, "e"),
                new Student(3, "a"),
                new Student(4, "d"),
                new Student(5, "b"));

        Db.SaveChanges();
        Db.ChangeTracker.Clear();
        Queries.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        Db.Dispose();
        _connection.Dispose();
    }

    /// <summary>
    /// Checks the items and the pagination info of the page 2 of 3, when there are 2 items per page.
    /// </summary>
    protected static void AssertSecondPage<T>(IPagedList<T> pagedList, params T[] expectedItems)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList, Is.EqualTo(expectedItems));
            Assert.That(pagedList.PageNumber, Is.EqualTo(2));
            Assert.That(pagedList.PageSize, Is.EqualTo(2));
            Assert.That(pagedList.TotalItemCount, Is.EqualTo(5));
            Assert.That(pagedList.TotalPageCount, Is.EqualTo(3));
            Assert.That(pagedList.HasPreviousPage, Is.True);
            Assert.That(pagedList.HasNextPage, Is.True);
        }
    }

    /// <summary>
    /// Checks that a count query and a query for one page have run.
    /// </summary>
    protected void AssertCountAndPageQueries()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Queries, Has.Count.EqualTo(2));
            Assert.That(Queries[0], Does.Contain("COUNT(*)"));
            Assert.That(Queries[1], Does.Contain("ORDER BY").And.Contain("LIMIT").And.Contain("OFFSET"));
        }
    }
}
