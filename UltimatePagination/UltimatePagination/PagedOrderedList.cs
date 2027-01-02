using System.Linq.Expressions;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public class PagedOrderedList<T, TKey> : PagedListBase<T>
{
    private PagedOrderedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(
            pageNumber,
            pageSize,
            totalItemCount)
    {
    }

    internal PagedOrderedList(
        IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<T, TKey>> orderByKeySelectorExpression,
        bool descending = false)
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
                descending
                    ? sourceItems
                        .OrderByDescending(orderByKeySelectorExpression)
                        .Skip(skipCount)
                        .Take(pageSize)
                        .AsEnumerable()
                    : sourceItems
                        .OrderBy(orderByKeySelectorExpression)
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
        PagedOrderedList<T, TKey> pagedList = new(pageNumber, pageSize, totalItemCount);

        pagedList.AddCurrentItems(currentItems);

        return pagedList;
    }
}

public class PagedOrderedList<TSource, TKey, TResult> : PagedListBase<TResult>
{
    private PagedOrderedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(
            pageNumber,
            pageSize,
            totalItemCount)
    {
    }

    internal PagedOrderedList(
        IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TKey>> orderByKeySelectorExpression,
        bool descending,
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
                descending
                    ? sourceItems
                        .OrderByDescending(orderByKeySelectorExpression)
                        .Skip(skipCount)
                        .Take(pageSize)
                        .Select(converter)
                        .AsEnumerable()
                    : sourceItems
                        .OrderBy(orderByKeySelectorExpression)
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
        PagedOrderedList<TSource, TKey, TResult> pagedList = new(pageNumber, pageSize, totalItemCount);

        pagedList.AddCurrentItems(currentItems);

        return pagedList;
    }
}
