using Microsoft.EntityFrameworkCore;
using UltimatePagination.Abstraction;

namespace UltimatePagination.EF.UnitTests;

public class PaginateAsyncTests : PaginationTestsBase
{
    [Test]
    public async Task PaginateAsync_KeepsSourceOrder()
    {
        var pagedList = await Db.Students.OrderBy(s => s.Name).PaginateAsync(2, 2);

        AssertSecondPage(pagedList, new Student(1, "c"), new Student(4, "d"));
        AssertCountAndPageQueries();
    }

    [Test]
    public async Task PaginateAsync_Converter()
    {
        var pagedList = await Db.Students.OrderBy(s => s.Id).PaginateAsync(2, 2, s => s.Name);

        AssertSecondPage(pagedList, "a", "d");
        AssertCountAndPageQueries();
    }

    [TestCase(false, new[] { 1, 4 })]
    [TestCase(true, new[] { 1, 5 })]
    public async Task PaginateAsync_Ordered(bool descending, int[] expectedIds)
    {
        var pagedList = await Db.Students.PaginateAsync(2, 2, s => s.Name, descending);

        AssertSecondPage(pagedList.Convert(s => s.Id), expectedIds);
        AssertCountAndPageQueries();
    }

    [TestCase(false, new[] { 1, 4 })]
    [TestCase(true, new[] { 1, 5 })]
    public async Task PaginateAsync_OrderedFirst(bool descending, int[] expectedIds)
    {
        var pagedList = await Db.Students.PaginateAsync(s => s.Name, descending, 2, 2);

        AssertSecondPage(pagedList.Convert(s => s.Id), expectedIds);
        AssertCountAndPageQueries();
    }

    [TestCase(false, new[] { "a", "d" })]
    [TestCase(true, new[] { "a", "e" })]
    public async Task PaginateAsync_Ordered_Converter(bool descending, string[] expected)
    {
        var pagedList = await Db.Students.PaginateAsync(2, 2, s => s.Id, descending, s => s.Name);

        AssertSecondPage(pagedList, expected);
        AssertCountAndPageQueries();
    }

    [TestCase(false, new[] { "a", "d" })]
    [TestCase(true, new[] { "a", "e" })]
    public async Task PaginateAsync_OrderedFirst_Converter(bool descending, string[] expected)
    {
        var pagedList = await Db.Students.PaginateAsync(s => s.Id, descending, 2, 2, s => s.Name);

        AssertSecondPage(pagedList, expected);
        AssertCountAndPageQueries();
    }

    [Test]
    public async Task PaginateAsync_Converter_SelectsOnlyUsedColumns()
    {
        await Db.Students.OrderBy(s => s.Id).PaginateAsync(1, 2);
        await Db.Students.OrderBy(s => s.Id).PaginateAsync(1, 2, s => s.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Queries[1], Does.Contain("\"Name\""));
            Assert.That(Queries[3], Does.Not.Contain("\"Name\""));
        }
    }

    [Test]
    public async Task PaginateAsync_OrderedByKey_ReplacesSourceOrder()
    {
        var pagedList = await Db.Students.OrderBy(s => s.Name).PaginateAsync(2, 2, s => s.Id, false);

        AssertSecondPage(pagedList.Convert(s => s.Id), 3, 4);
    }

    [TestCaseSource(nameof(Overloads))]
    public async Task PaginateAsync_AfterLastPage_RunsOnlyCountQuery(object overload)
    {
        var pagedList = await _Paginate(overload, 4, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList, Is.Empty);
            Assert.That(pagedList.TotalItemCount, Is.EqualTo(5));
            Assert.That(pagedList.TotalPageCount, Is.EqualTo(3));
            Assert.That(Queries, Has.Count.EqualTo(1));
        }
    }

    [TestCaseSource(nameof(Overloads))]
    public async Task PaginateAsync_NoRows_RunsOnlyCountQuery(object overload)
    {
        await Db.Students.ExecuteDeleteAsync();
        Queries.Clear();

        var pagedList = await _Paginate(overload, 1, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList, Is.Empty);
            Assert.That(pagedList.TotalItemCount, Is.Zero);
            Assert.That(Queries, Has.Count.EqualTo(1));
        }
    }

    [TestCaseSource(nameof(Overloads))]
    public void PaginateAsync_InvalidArguments_ThrowsWithoutQuery(object overload)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                async () => await _Paginate(overload, 0, 1),
                Throws.TypeOf<ArgumentOutOfRangeException>()
                    .With.Property(nameof(ArgumentException.ParamName)).EqualTo("pageNumber"));
            Assert.That(
                async () => await _Paginate(overload, 1, 0),
                Throws.TypeOf<ArgumentOutOfRangeException>()
                    .With.Property(nameof(ArgumentException.ParamName)).EqualTo("pageSize"));
            Assert.That(Queries, Is.Empty);
        }
    }

    [TestCaseSource(nameof(Overloads))]
    public void PaginateAsync_Canceled_Throws(object overload)
    {
        Assert.That(
            async () => await _Paginate(overload, 1, 2, new CancellationToken(canceled: true)),
            Throws.InstanceOf<OperationCanceledException>());
    }

    #region private

    private delegate Task<IPagedList<string>> Overload(
        IQueryable<Student> source,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken);

    // Passed as object, because the delegate uses the internal class Student.
    private static IEnumerable<TestCaseData> Overloads()
    {
        yield return _Case(
            "page",
            async (source, pageNumber, pageSize, token) =>
                (await source.PaginateAsync(pageNumber, pageSize, token)).Convert(s => s.Name));
        yield return _Case(
            "page, converter",
            (source, pageNumber, pageSize, token) =>
                source.PaginateAsync(pageNumber, pageSize, s => s.Name, token));
        yield return _Case(
            "page, order",
            async (source, pageNumber, pageSize, token) =>
                (await source.PaginateAsync(pageNumber, pageSize, s => s.Id, false, token)).Convert(s => s.Name));
        yield return _Case(
            "page, order, converter",
            (source, pageNumber, pageSize, token) =>
                source.PaginateAsync(pageNumber, pageSize, s => s.Id, false, s => s.Name, token));
        yield return _Case(
            "order, page",
            async (source, pageNumber, pageSize, token) =>
                (await source.PaginateAsync(s => s.Id, false, pageNumber, pageSize, token)).Convert(s => s.Name));
        yield return _Case(
            "order, page, converter",
            (source, pageNumber, pageSize, token) =>
                source.PaginateAsync(s => s.Id, false, pageNumber, pageSize, s => s.Name, token));
    }

    private static TestCaseData _Case(string name, Overload overload)
    {
        return new TestCaseData(overload).SetArgDisplayNames(name);
    }

    private Task<IPagedList<string>> _Paginate(
        object overload,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return ((Overload)overload)(Db.Students, pageNumber, pageSize, cancellationToken);
    }

    #endregion
}
