using System.Linq.Expressions;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public class PagedList<T> : PagedListBase<T>
{
    private PagedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(pageNumber, pageSize, totalItemCount)
    {
    }

    internal PagedList(
        IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize)
        : base(pageNumber, pageSize, ValidateAndCount(sourceItems, pageNumber, pageSize))
    {
        if (PageOffset.TryGetSkipCount(pageNumber, pageSize, TotalItemCount, out int skipCount))
        {
            var items =
                sourceItems
                    .Skip(skipCount)
                    .Take(pageSize)
                    .AsEnumerable();

            CurrentPageItems.AddRange(items);
        }
    }

    internal PagedList(
        IEnumerable<T> sourceItems,
        int pageNumber,
        int pageSize)
        : this(
            sourceItems.AsQueryable(),
            pageNumber,
            pageSize)
    {
    }

    public static IPagedList<T> Create(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        IEnumerable<T> currentItems)
    {
        var pagedList = new PagedList<T>(pageNumber, pageSize, totalItemCount);

        if (totalItemCount > 0)
        {
            pagedList.CurrentPageItems.AddRange(currentItems);
        }

        return pagedList;
    }
}

public class PagedList<TSource, TResult> : PagedListBase<TResult>
{
    private PagedList(
        int pageNumber,
        int pageSize,
        int totalItemCount)
        : base(pageNumber, pageSize, totalItemCount)
    {
    }

    internal PagedList(
        IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> converter)
        : base(pageNumber, pageSize, ValidateAndCount(sourceItems, pageNumber, pageSize))
    {
        if (PageOffset.TryGetSkipCount(pageNumber, pageSize, TotalItemCount, out int skipCount))
        {
            var items =
                sourceItems
                    .Skip(skipCount)
                    .Take(pageSize)
                    .Select(converter)
                    .AsEnumerable();

            CurrentPageItems.AddRange(items);
        }
    }

    internal PagedList(
        IEnumerable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Func<TSource, TResult> converter)
        : this(
            sourceItems.AsQueryable(),
            pageNumber,
            pageSize,
            source => converter(source))
    {
    }

    public static IPagedList<TResult> Create(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        IEnumerable<TResult> currentItems)
    {
        var pagedList = new PagedList<TSource, TResult>(pageNumber, pageSize, totalItemCount);

        if (totalItemCount > 0)
        {
            pagedList.CurrentPageItems.AddRange(currentItems);
        }

        return pagedList;
    }
}
