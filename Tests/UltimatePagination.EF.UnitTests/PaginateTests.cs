namespace UltimatePagination.EF.UnitTests;

/// <summary>
/// Tests where the synchronous <c>Paginate()</c> of <c>UltimatePagination</c> runs: on the DB side or in memory.
/// </summary>
public class PaginateTests : PaginationTestsBase
{
    [Test]
    public void Paginate_Queryable_PagesInDatabase()
    {
        var pagedList = Db.Students.OrderBy(s => s.Name).Paginate(2, 2, s => s.Id);

        AssertSecondPage(pagedList, 1, 4);
        AssertCountAndPageQueries();
    }

    [Test]
    public void Paginate_Queryable_Ordered_PagesInDatabase()
    {
        var pagedList = Db.Students.Paginate(2, 2, s => s.Name, false, s => s.Id);

        AssertSecondPage(pagedList, 1, 4);
        AssertCountAndPageQueries();
    }

    [Test]
    public void Paginate_QueryableAsEnumerable_PagesInDatabase()
    {
        IEnumerable<Student> students = Db.Students.OrderBy(s => s.Name);

        var pagedList = students.Paginate(2, 2);

        AssertSecondPage(pagedList, new Student(1, "c"), new Student(4, "d"));
        AssertCountAndPageQueries();
    }

    [Test]
    public void Paginate_QueryableAsEnumerable_Converter_PagesInDatabase()
    {
        IEnumerable<Student> students = Db.Students.OrderBy(s => s.Name);

        var pagedList = students.Paginate(2, 2, s => s.Id);

        AssertSecondPage(pagedList, 1, 4);
        AssertCountAndPageQueries();
    }

    // Some databases cannot run another query (e.g. by lazy loading) while a data reader is open.
    [Test]
    public void Paginate_QueryableAsEnumerable_Converter_RunsAfterReaderIsClosed()
    {
        IEnumerable<Student> students = Db.Students.OrderBy(s => s.Name);

        var openReaderCounts = students.Paginate(2, 2, _ => OpenReaderCount);

        AssertSecondPage(openReaderCounts, 0, 0);
    }

    // A Func cannot be translated to SQL, as described in the README.
    [Test]
    public void Paginate_FuncKeySelector_LoadsAllRows()
    {
        Func<Student, string> keySelector = s => s.Name;

        var pagedList = Db.Students.Paginate(2, 2, keySelector, false);

        AssertSecondPage(pagedList, new Student(1, "c"), new Student(4, "d"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Queries, Has.Count.EqualTo(1));
            Assert.That(Queries[0], Does.Not.Contain("ORDER BY").And.Not.Contain("LIMIT"));
        }
    }
}
