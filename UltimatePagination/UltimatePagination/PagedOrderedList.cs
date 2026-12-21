using System.Linq.Expressions;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public class PagedOrderedList<T, TKey> : PagedListBase<T>
{
    private PagedOrderedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(pageNumber, pageSize, totalItemCount)
    {
    }

    internal PagedOrderedList(
        IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<T, TKey>> orderByKeySelectorExpression,
        bool descending = false)
        : base(pageNumber, pageSize, ValidateAndCount(sourceItems, pageNumber, pageSize))
    {
        if (PageOffset.TryGetSkipCount(pageNumber, pageSize, TotalItemCount, out int skipCount))
        {
            var items =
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

    internal PagedOrderedList(
        IEnumerable<T> sourceItems,
        int pageNumber,
        int pageSize,
        Func<T, TKey> orderByKeySelector,
        bool descending = false)
        : this(
            sourceItems.AsQueryable(),
            pageNumber,
            pageSize,
            source => orderByKeySelector(source),
            descending)
    {
    }

    public static IPagedList<T> Create(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        IEnumerable<T> currentItems)
    {
        var pagedList = new PagedOrderedList<T, TKey>(pageNumber, pageSize, totalItemCount);

        if (totalItemCount > 0)
        {
            pagedList.CurrentPageItems.AddRange(currentItems);
        }

        return pagedList;
    }
}

public class PagedOrderedList<TSource, TKey, TResult> : PagedListBase<TResult>
{
    private PagedOrderedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(pageNumber, pageSize, totalItemCount)
    {
    }

    internal PagedOrderedList(
        IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TKey>> orderByKeySelectorExpression,
        bool descending,
        Expression<Func<TSource, TResult>> converter)
        : base(pageNumber, pageSize, ValidateAndCount(sourceItems, pageNumber, pageSize))
    {
        if (PageOffset.TryGetSkipCount(pageNumber, pageSize, TotalItemCount, out int skipCount))
        {
            var items =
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

    internal PagedOrderedList(
        IEnumerable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Func<TSource, TKey> orderByKeySelector,
        bool descending,
        Func<TSource, TResult> converter)
        : this(
            sourceItems.AsQueryable(),
            pageNumber,
            pageSize,
            source => orderByKeySelector(source),
            descending,
            source => converter(source))
    {
    }

    public static IPagedList<TResult> Create(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        IEnumerable<TResult> currentItems)
    {
        var pagedList = new PagedOrderedList<TSource, TKey, TResult>(pageNumber, pageSize, totalItemCount);

        if (totalItemCount > 0)
        {
            pagedList.CurrentPageItems.AddRange(currentItems);
        }

        return pagedList;
    }
}
