using UltimatePagination.Abstraction;

namespace UltimatePagination.EF.UnitTests;

/// <summary>
/// Tests where the synchronous <c>Paginate()</c> of <c>UltimatePagination</c> pages on the DB side.
/// </summary>
public class PaginateTests : PaginationTestsBase
{
    [Test]
    public void Paginate_Queryable_PagesInDatabase()
    {
        IPagedList<int> pagedList = Db.Students.OrderBy(s => s.Name).Paginate(2, 2, s => s.Id);

        AssertSecondPage(pagedList, 1, 4);
        AssertCountAndPageQueries();
    }

    [Test]
    public void Paginate_Queryable_Ordered_PagesInDatabase()
    {
        IPagedList<int> pagedList = Db.Students.Paginate(2, 2, s => s.Name, false, s => s.Id);

        AssertSecondPage(pagedList, 1, 4);
        AssertCountAndPageQueries();
    }

    [Test]
    public void Paginate_QueryableAsEnumerable_PagesInDatabase()
    {
        IEnumerable<Student> students = Db.Students.OrderBy(s => s.Name);

        IPagedList<Student> pagedList = students.Paginate(2, 2);

        AssertSecondPage(pagedList, new Student(1, "c"), new Student(4, "d"));
        AssertCountAndPageQueries();
    }

    [Test]
    public void Paginate_QueryableAsEnumerable_Converter_PagesInDatabase()
    {
        IEnumerable<Student> students = Db.Students.OrderBy(s => s.Name);

        IPagedList<int> pagedList = students.Paginate(2, 2, s => s.Id);

        AssertSecondPage(pagedList, 1, 4);
        AssertCountAndPageQueries();
    }

    [Test]
    public void Paginate_Queryable_Converter_SelectsOnlyUsedColumns()
    {
        Db.Students.OrderBy(s => s.Name).Paginate(2, 2, s => s.Name);
        Db.Students.Paginate(2, 2, s => s.Name, false, s => s.Name);
        Db.Students.Paginate(s => s.Name, false, 2, 2, s => s.Name);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Queries[1], Does.Not.Contain("\"Id\""));
            Assert.That(Queries[3], Does.Not.Contain("\"Id\""));
            Assert.That(Queries[5], Does.Not.Contain("\"Id\""));
        }
    }

    [TestCase(false, new[] { 1, 4 })]
    [TestCase(true, new[] { 1, 5 })]
    public void Paginate_QueryableAsEnumerable_Ordered_PagesInDatabase(bool descending, int[] expectedIds)
    {
        IEnumerable<Student> students = Db.Students;

        Func<IPagedList<int>>[] overloads =
        [
            () => students.Paginate(2, 2, s => s.Name, descending).Convert(s => s.Id),
            () => students.Paginate(2, 2, s => s.Name, descending, s => s.Id),
            () => students.Paginate(s => s.Name, descending, 2, 2).Convert(s => s.Id),
            () => students.Paginate(s => s.Name, descending, 2, 2, s => s.Id),
        ];

        using (Assert.EnterMultipleScope())
        {
            foreach (Func<IPagedList<int>> paginate in overloads)
            {
                Queries.Clear();

                AssertSecondPage(paginate(), expectedIds);
                AssertCountAndPageQueries();
            }
        }
    }

    [Test]
    public void Paginate_QueryableAsEnumerable_Ordered_AfterLastPage_RunsOnlyCountQuery()
    {
        IEnumerable<Student> students = Db.Students;

        IPagedList<Student> pagedList = students.Paginate(4, 2, s => s.Name, false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList, Is.Empty);
            Assert.That(pagedList.TotalItemCount, Is.EqualTo(5));
            Assert.That(Queries, Has.Count.EqualTo(1));
        }
    }

    // Some databases cannot run another query (e.g. by lazy loading) while a data reader is open.
    [Test]
    public void Paginate_FuncConverter_RunsAfterReaderIsClosed()
    {
        IEnumerable<Student> students = Db.Students.OrderBy(s => s.Name);

        using (Assert.EnterMultipleScope())
        {
            AssertSecondPage(students.Paginate(2, 2).Convert(_ => OpenReaderCount), 0, 0);
            AssertSecondPage(students.Paginate(2, 2, _ => OpenReaderCount), 0, 0);
            AssertSecondPage(students.Paginate(2, 2, s => s.Name, false, _ => OpenReaderCount), 0, 0);
            AssertSecondPage(students.Paginate(s => s.Name, false, 2, 2, _ => OpenReaderCount), 0, 0);
        }
    }

    // A method group or a Func variable chooses the IEnumerable overload, which must not load all rows.
    [Test]
    public void Paginate_Queryable_FuncConverter_PagesInDatabase()
    {
        Func<Student, int> getId = _GetId;

        Func<IPagedList<int>>[] overloads =
        [
            () => Db.Students.OrderBy(s => s.Name).Paginate(2, 2, _GetId),
            () => Db.Students.OrderBy(s => s.Name).Paginate(2, 2, getId),
            () => Db.Students.Paginate(2, 2, s => s.Name, false, _GetId),
            () => Db.Students.Paginate(2, 2, s => s.Name, false, getId),
            () => Db.Students.Paginate(s => s.Name, false, 2, 2, _GetId),
            () => Db.Students.Paginate(s => s.Name, false, 2, 2, getId),
        ];

        using (Assert.EnterMultipleScope())
        {
            foreach (Func<IPagedList<int>> paginate in overloads)
            {
                Queries.Clear();

                AssertSecondPage(paginate(), 1, 4);
                AssertCountAndPageQueries();
            }
        }
    }

    private static int _GetId(Student student)
    {
        return student.Id;
    }
}
