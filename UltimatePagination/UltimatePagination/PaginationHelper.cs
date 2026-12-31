using System.Linq.Expressions;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public static class PaginationHelper
{
    #region Paginate -> PagedList

    public static IPagedList<T> Paginate<T>(
        this IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);

        return new PagedList<T>(
            sourceItems,
            pageNumber,
            pageSize);
    }

    public static IPagedList<T> Paginate<T>(
        this IEnumerable<T> sourceItems,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);

        if (sourceItems is IQueryable<T> queryable)
        {
            return queryable.Paginate(pageNumber, pageSize);
        }

        (IEnumerable<T> currentItems, int totalItemCount) =
            _GetPage(
                sourceItems,
                pageNumber,
                pageSize,
                null);

        return PagedList<T>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    public static IPagedList<TResult> Paginate<TSource, TResult>(
        this IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> converter)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(converter);

        return new PagedList<TSource, TResult>(
            sourceItems,
            pageNumber,
            pageSize,
            converter);
    }

    public static IPagedList<TResult> Paginate<TSource, TResult>(
        this IEnumerable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Func<TSource, TResult> converter)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(converter);

        if (sourceItems is IQueryable<TSource> queryable)
        {
            // Convert after the page is loaded: inside the query, the converter would run while the data reader is open,
            // and fail on some databases if it runs another query (e.g. by lazy loading).
            return queryable.Paginate(pageNumber, pageSize).Convert(converter);
        }

        (IEnumerable<TSource> currentItems, int totalItemCount) =
            _GetPage(
                sourceItems,
                pageNumber,
                pageSize,
                null);

        return PagedList<TSource, TResult>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems.Select(converter));
    }

    #endregion

    #region Paginate -> PagedOrderedList

    public static IPagedList<T> Paginate<T, TKey>(
        this IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<T, TKey>> orderByKeySelectorExpression,
        bool descending)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelectorExpression);

        return new PagedOrderedList<T, TKey>(
            sourceItems,
            pageNumber,
            pageSize,
            orderByKeySelectorExpression,
            descending);
    }

    /// <summary>
    /// Orders and paginates the items in memory.
    /// </summary>
    /// <remarks>
    /// A <see cref="Func{T, TResult}"/> key selector cannot be translated to SQL, so if the source is
    /// an <see cref="IQueryable{T}"/>, all of its rows are loaded before ordering.
    /// To order on the DB side, call the <see cref="IQueryable{T}"/> overload with an expression.
    /// </remarks>
    public static IPagedList<T> Paginate<T, TKey>(
        this IEnumerable<T> sourceItems,
        int pageNumber,
        int pageSize,
        Func<T, TKey> orderByKeySelector,
        bool descending)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelector);

        (IEnumerable<T> currentItems, int totalItemCount) =
            _GetPage(
                sourceItems,
                pageNumber,
                pageSize,
                items =>
                    _Order(
                        items,
                        orderByKeySelector,
                        descending));

        return PagedOrderedList<T, TKey>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    public static IPagedList<TResult> Paginate<TSource, TKey, TResult>(
        this IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TKey>> orderByKeySelectorExpression,
        bool descending,
        Expression<Func<TSource, TResult>> converter)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelectorExpression);
        ArgumentNullException.ThrowIfNull(converter);

        return new PagedOrderedList<TSource, TKey, TResult>(
            sourceItems,
            pageNumber,
            pageSize,
            orderByKeySelectorExpression,
            descending,
            converter);
    }

    /// <summary>
    /// Orders and paginates the items in memory.
    /// </summary>
    /// <remarks>
    /// A <see cref="Func{T, TResult}"/> key selector cannot be translated to SQL, so if the source is
    /// an <see cref="IQueryable{T}"/>, all of its rows are loaded before ordering.
    /// To order on the DB side, call the <see cref="IQueryable{T}"/> overload with an expression.
    /// </remarks>
    public static IPagedList<TResult> Paginate<TSource, TKey, TResult>(
        this IEnumerable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Func<TSource, TKey> orderByKeySelector,
        bool descending,
        Func<TSource, TResult> converter)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelector);
        ArgumentNullException.ThrowIfNull(converter);

        (IEnumerable<TSource> currentItems, int totalItemCount) =
            _GetPage(
                sourceItems,
                pageNumber,
                pageSize,
                items =>
                    _Order(
                        items,
                        orderByKeySelector,
                        descending));

        return PagedOrderedList<TSource, TKey, TResult>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems.Select(converter));
    }

    #endregion

    #region Paginate 2 -> PagedOrderedList

    public static IPagedList<T> Paginate<T, TKey>(
        this IQueryable<T> sourceItems,
        Expression<Func<T, TKey>> orderByKeySelectorExpression,
        bool descending,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelectorExpression);

        return new PagedOrderedList<T, TKey>(
            sourceItems,
            pageNumber,
            pageSize,
            orderByKeySelectorExpression,
            descending);
    }

    /// <summary>
    /// Orders and paginates the items in memory.
    /// </summary>
    /// <remarks>
    /// A <see cref="Func{T, TResult}"/> key selector cannot be translated to SQL, so if the source is
    /// an <see cref="IQueryable{T}"/>, all of its rows are loaded before ordering.
    /// To order on the DB side, call the <see cref="IQueryable{T}"/> overload with an expression.
    /// </remarks>
    public static IPagedList<T> Paginate<T, TKey>(
        this IEnumerable<T> sourceItems,
        Func<T, TKey> orderByKeySelector,
        bool descending,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelector);

        (IEnumerable<T> currentItems, int totalItemCount) =
            _GetPage(
                sourceItems,
                pageNumber,
                pageSize,
                items =>
                    _Order(
                        items,
                        orderByKeySelector,
                        descending));

        return PagedOrderedList<T, TKey>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    public static IPagedList<TResult> Paginate<TSource, TKey, TResult>(
        this IQueryable<TSource> sourceItems,
        Expression<Func<TSource, TKey>> orderByKeySelectorExpression,
        bool descending,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> converter)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelectorExpression);
        ArgumentNullException.ThrowIfNull(converter);

        return new PagedOrderedList<TSource, TKey, TResult>(
            sourceItems,
            pageNumber,
            pageSize,
            orderByKeySelectorExpression,
            descending,
            converter);
    }

    /// <summary>
    /// Orders and paginates the items in memory.
    /// </summary>
    /// <remarks>
    /// A <see cref="Func{T, TResult}"/> key selector cannot be translated to SQL, so if the source is
    /// an <see cref="IQueryable{T}"/>, all of its rows are loaded before ordering.
    /// To order on the DB side, call the <see cref="IQueryable{T}"/> overload with an expression.
    /// </remarks>
    public static IPagedList<TResult> Paginate<TSource, TKey, TResult>(
        this IEnumerable<TSource> sourceItems,
        Func<TSource, TKey> orderByKeySelector,
        bool descending,
        int pageNumber,
        int pageSize,
        Func<TSource, TResult> converter)
    {
        ArgumentNullException.ThrowIfNull(sourceItems);
        ArgumentNullException.ThrowIfNull(orderByKeySelector);
        ArgumentNullException.ThrowIfNull(converter);

        (IEnumerable<TSource> currentItems, int totalItemCount) =
            _GetPage(
                sourceItems,
                pageNumber,
                pageSize,
                items =>
                    _Order(
                        items,
                        orderByKeySelector,
                        descending));

        return PagedOrderedList<TSource, TKey, TResult>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems.Select(converter));
    }

    #endregion

    #region In-memory paging

    /// <summary>
    /// Gets the items of the page and the total count, enumerating the source at most once.
    /// The source is buffered only when its count is not available without enumerating it.
    /// </summary>
    private static (IEnumerable<T> PageItems, int TotalItemCount) _GetPage<T>(
        IEnumerable<T> sourceItems,
        int pageNumber,
        int pageSize,
        Func<IEnumerable<T>, IEnumerable<T>>? order)
    {
        PageOffset.Validate(pageNumber, pageSize);

        if (!sourceItems.TryGetNonEnumeratedCount(out int totalItemCount))
        {
            List<T> bufferedItems = sourceItems.ToList();

            sourceItems = bufferedItems;
            totalItemCount = bufferedItems.Count;
        }

        if (!PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount))
        {
            return ([], totalItemCount);
        }

        IEnumerable<T> items = order?.Invoke(sourceItems) ?? sourceItems;

        IEnumerable<T> pageItems =
            items
                .Skip(skipCount)
                .Take(pageSize);

        return (pageItems, totalItemCount);
    }

    private static IEnumerable<T> _Order<T, TKey>(
        IEnumerable<T> sourceItems,
        Func<T, TKey> orderByKeySelector,
        bool descending)
    {
        return
            descending
                ? sourceItems.OrderByDescending(orderByKeySelector)
                : sourceItems.OrderBy(orderByKeySelector);
    }

    #endregion

    #region Wrap

    public static PagedListWrapper<T> Wrap<T>(this IPagedList<T> pagedList)
    {
        ArgumentNullException.ThrowIfNull(pagedList);

        return new PagedListWrapper<T>
        {
            TotalPageCount = pagedList.TotalPageCount,
            TotalItemCount = pagedList.TotalItemCount,
            PageNumber = pagedList.PageNumber,
            PageSize = pagedList.PageSize,
            HasPreviousPage = pagedList.HasPreviousPage,
            HasNextPage = pagedList.HasNextPage,
            Items = pagedList.ToList(),
        };
    }

    #endregion

    #region Convert

    public static IPagedList<TResult> Convert<TSource, TResult>(
        this IPagedList<TSource> pagedList,
        Func<TSource, TResult> converter)
    {
        ArgumentNullException.ThrowIfNull(pagedList);
        ArgumentNullException.ThrowIfNull(converter);

        return PagedList<TResult>.Create(
            pagedList.PageNumber,
            pagedList.PageSize,
            pagedList.TotalItemCount,
            pagedList.Select(converter));
    }

    #endregion Convert
}
