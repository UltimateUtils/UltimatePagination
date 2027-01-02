using System.Linq.Expressions;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public class PagedList<T> : PagedListBase<T>
{
    private PagedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(
            pageNumber,
            pageSize,
            totalItemCount)
    {
    }

    internal PagedList(
        IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize)
        : base(
            pageNumber,
            pageSize,
            ValidateAndCount(
                sourceItems,
                pageNumber,
                pageSize))
    {
        if (PageOffset.TryGetSkipCount(pageNumber, pageSize, TotalItemCount, out int skipCount))
        {
            IEnumerable<T> items =
                sourceItems
                    .Skip(skipCount)
                    .Take(pageSize)
                    .AsEnumerable();

            CurrentPageItems.AddRange(items);
        }
    }

    /// <summary>
    /// Creates a paged list from the items of the page that are already loaded.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// There are more items than the page size, or there are items although the total count is 0.
    /// </exception>
    public static IPagedList<T> Create(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        IEnumerable<T> currentItems)
    {
        PagedList<T> pagedList = new(pageNumber, pageSize, totalItemCount);

        pagedList.AddCurrentItems(currentItems);

        return pagedList;
    }
}

public class PagedList<TSource, TResult> : PagedListBase<TResult>
{
    private PagedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(
            pageNumber,
            pageSize,
            totalItemCount)
    {
    }

    internal PagedList(
        IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> converter)
        : base(
            pageNumber,
            pageSize,
            ValidateAndCount(
                sourceItems,
                pageNumber,
                pageSize))
    {
        if (PageOffset.TryGetSkipCount(pageNumber, pageSize, TotalItemCount, out int skipCount))
        {
            IEnumerable<TResult> items =
                sourceItems
                    .Skip(skipCount)
                    .Take(pageSize)
                    .Select(converter)
                    .AsEnumerable();

            CurrentPageItems.AddRange(items);
        }
    }

    /// <summary>
    /// Creates a paged list from the items of the page that are already loaded.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// There are more items than the page size, or there are items although the total count is 0.
    /// </exception>
    public static IPagedList<TResult> Create(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        IEnumerable<TResult> currentItems)
    {
        PagedList<TSource, TResult> pagedList = new(pageNumber, pageSize, totalItemCount);

        pagedList.AddCurrentItems(currentItems);

        return pagedList;
    }
}
