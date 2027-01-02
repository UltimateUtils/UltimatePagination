using System.Collections;
using UltimatePagination.Abstraction;

namespace UltimatePagination.UnitTests;

public class PagedListTests
{
    [TestCase(0, 10, 0)]
    [TestCase(1, 10, 1)]
    [TestCase(10, 10, 1)]
    [TestCase(11, 10, 2)]
    [TestCase(int.MaxValue, 1, int.MaxValue)]
    [TestCase(int.MaxValue, int.MaxValue, 1)]
    public void TotalPageCount(int totalItemCount, int pageSize, int expected)
    {
        IPagedList<int> pagedList = PagedList<int>.Create(1, pageSize, totalItemCount, []);

        Assert.That(pagedList.TotalPageCount, Is.EqualTo(expected));
    }

    // 3 pages
    [TestCase(1, 25, false, true)]
    [TestCase(2, 25, true, true)]
    [TestCase(3, 25, true, false)]
    // After the last page
    [TestCase(4, 25, false, false)]
    // Only one page
    [TestCase(1, 5, false, false)]
    // No items
    [TestCase(1, 0, false, false)]
    [TestCase(2, 0, false, false)]
    public void HasPreviousPage_HasNextPage(int pageNumber, int totalItemCount, bool hasPrevious, bool hasNext)
    {
        IPagedList<int> pagedList = PagedList<int>.Create(pageNumber, 10, totalItemCount, []);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList.HasPreviousPage, Is.EqualTo(hasPrevious));
            Assert.That(pagedList.HasNextPage, Is.EqualTo(hasNext));
        }
    }

    [Test]
    public void Items()
    {
        IPagedList<string> pagedList = PagedList<string>.Create(2, 3, 5, ["d", "e"]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList.PageNumber, Is.EqualTo(2));
            Assert.That(pagedList.PageSize, Is.EqualTo(3));
            Assert.That(pagedList.TotalItemCount, Is.EqualTo(5));
            Assert.That(pagedList, Has.Count.EqualTo(2));
            Assert.That(pagedList[0], Is.EqualTo("d"));
            Assert.That(pagedList[1], Is.EqualTo("e"));
            Assert.That(pagedList.ToArray(), Is.EqualTo(["d", "e"]));
            Assert.That(((IEnumerable)pagedList).Cast<string>(), Is.EqualTo(["d", "e"]));
            Assert.That(() => pagedList[2], Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }

    [TestCaseSource(nameof(_CreateMethods))]
    public void Create_InvalidNumbers_Throws(CreateMethod create)
    {
        using (Assert.EnterMultipleScope())
        {
            _AssertOutOfRange(() => create(0, 1, 1, []), "pageNumber");
            _AssertOutOfRange(() => create(1, 0, 1, []), "pageSize");
            _AssertOutOfRange(() => create(1, 1, -1, []), "totalItemCount");
        }
    }

    [TestCaseSource(nameof(_CreateMethods))]
    public void Create_MoreItemsThanPageSize_Throws(CreateMethod create)
    {
        Assert.That(
            () => create(1, 2, 10, [1, 2, 3]),
            Throws
                .TypeOf<ArgumentException>()
                .With.Property(nameof(ArgumentException.ParamName))
                .EqualTo("currentItems"));
    }

    [TestCaseSource(nameof(_CreateMethods))]
    public void Create_ItemsWithoutTotalItemCount_Throws(CreateMethod create)
    {
        Assert.That(
            () => create(1, 2, 0, [1]),
            Throws
                .TypeOf<ArgumentException>()
                .With.Property(nameof(ArgumentException.ParamName))
                .EqualTo("currentItems"));
    }

    [TestCaseSource(nameof(_CreateMethods))]
    public void Create_NullItems_Throws(CreateMethod create)
    {
        Assert.That(
            () => create(1, 2, 1, null!),
            Throws
                .TypeOf<ArgumentNullException>()
                .With.Property(nameof(ArgumentException.ParamName))
                .EqualTo("currentItems"));
    }

    // Rows can be inserted between the count query and the item query.
    [TestCaseSource(nameof(_CreateMethods))]
    public void Create_MoreItemsThanTotalItemCount_IsAllowed(CreateMethod create)
    {
        IPagedList<int> pagedList = create(1, 2, 1, [1, 2]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList, Is.EqualTo([1, 2]));
            Assert.That(pagedList.TotalItemCount, Is.EqualTo(1));
        }
    }

    public delegate IPagedList<int> CreateMethod(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        IEnumerable<int> currentItems);

    private static IEnumerable<TestCaseData> _CreateMethods()
    {
        yield return _Case(PagedList<int>.Create, "PagedList<T>");
        yield return _Case(PagedList<string, int>.Create, "PagedList<TSource, TResult>");
        yield return _Case(PagedOrderedList<int, string>.Create, "PagedOrderedList<T, TKey>");
        yield return _Case(PagedOrderedList<string, string, int>.Create, "PagedOrderedList<TSource, TKey, TResult>");
    }

    #region private

    private static TestCaseData _Case(CreateMethod create, string name)
    {
        return new TestCaseData(create).SetArgDisplayNames(name);
    }

    private static void _AssertOutOfRange(Action action, string paramName)
    {
        Assert.That(
            () => action(),
            Throws
                .TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentException.ParamName))
                .EqualTo(paramName));
    }

    #endregion
}
