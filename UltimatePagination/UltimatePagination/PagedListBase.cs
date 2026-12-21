using System.Collections;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public abstract class PagedListBase<T> : IPagedList<T>
{
    protected readonly List<T> CurrentPageItems = [];

    protected internal PagedListBase(
        int pageNumber,
        int pageSize,
        int totalItemCount)
    {
        PageOffset.Validate(pageNumber, pageSize);

        if (totalItemCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalItemCount), totalItemCount, "TotalItemCount cannot be less than 0.");
        }

        PageNumber = pageNumber;
        PageSize = pageSize;
        TotalItemCount = totalItemCount;

        TotalPageCount =
            TotalItemCount > 0
                ? (int)Math.Ceiling(TotalItemCount / (double)PageSize)
                : 0;

        bool isPageNumberGood = TotalPageCount > 0 && PageNumber <= TotalPageCount;
        HasPreviousPage = isPageNumberGood && PageNumber > 1;
        HasNextPage = isPageNumberGood && PageNumber < TotalPageCount;
    }

    /// <summary>
    /// Validates the paging arguments before running the count query.
    /// </summary>
    private protected static int ValidateAndCount<TSource>(
        IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize)
    {
        PageOffset.Validate(pageNumber, pageSize);

        return sourceItems.Count();
    }

    public int Count => CurrentPageItems.Count;

    public T this[int index] => CurrentPageItems[index];

    public int TotalPageCount { get; }

    public int TotalItemCount { get; }

    public int PageNumber { get; }

    public int PageSize { get; }

    public bool HasPreviousPage { get; }

    public bool HasNextPage { get; }

    public IEnumerator<T> GetEnumerator()
    {
        return CurrentPageItems.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
