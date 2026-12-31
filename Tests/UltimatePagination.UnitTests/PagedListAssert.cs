using UltimatePagination.Abstraction;

namespace UltimatePagination.UnitTests;

internal static class PagedListAssert
{
    /// <summary>
    /// Checks the items and the pagination info of the page 2 of 3, when there are 5 items and 2 per page.
    /// </summary>
    public static void IsSecondPage<T>(IPagedList<T> pagedList, params T[] expectedItems)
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
}
