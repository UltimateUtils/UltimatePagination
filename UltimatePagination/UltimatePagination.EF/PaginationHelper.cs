using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UltimatePagination.Abstraction;

namespace UltimatePagination.EF;

public static class PaginationHelper
{
    #region PaginateAsync -> PagedList

    public static async Task<IPagedList<T>> PaginateAsync<T>(
        this IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        PageOffset.Validate(pageNumber, pageSize);

        int totalItemCount = await sourceItems.CountAsync(cancellationToken).ConfigureAwait(false);

        if (!PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount))
        {
            return PagedList<T>.Create(
                pageNumber,
                pageSize,
                totalItemCount,
                []);
        }

        var currentItems =
            await sourceItems
                .Skip(skipCount)
                .Take(pageSize)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        return PagedList<T>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    public static async Task<IPagedList<TResult>> PaginateAsync<TSource, TResult>(
        this IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> converter,
        CancellationToken cancellationToken = default)
    {
        PageOffset.Validate(pageNumber, pageSize);

        int totalItemCount = await sourceItems.CountAsync(cancellationToken).ConfigureAwait(false);

        if (!PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount))
        {
            return PagedList<TSource, TResult>.Create(
                pageNumber,
                pageSize,
                totalItemCount,
                []);
        }

        var currentItems =
            await sourceItems
                .Skip(skipCount)
                .Take(pageSize)
                .Select(converter)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

        return PagedList<TSource, TResult>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    #endregion

    #region PaginateAsync -> PagedOrderedList

    public static async Task<IPagedList<T>> PaginateAsync<T, TKey>(
        this IQueryable<T> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<T, TKey>> orderByKeySelectorExpression,
        bool descending,
        CancellationToken cancellationToken = default)
    {
        PageOffset.Validate(pageNumber, pageSize);

        int totalItemCount = await sourceItems.CountAsync(cancellationToken).ConfigureAwait(false);

        if (!PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount))
        {
            return PagedOrderedList<T, TKey>.Create(
                pageNumber,
                pageSize,
                totalItemCount,
                []);
        }

        var currentItems =
            descending
                ? await sourceItems
                    .OrderByDescending(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false)
                : await sourceItems
                    .OrderBy(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

        return PagedOrderedList<T, TKey>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    public static async Task<IPagedList<TResult>> PaginateAsync<TSource, TKey, TResult>(
        this IQueryable<TSource> sourceItems,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TKey>> orderByKeySelectorExpression,
        bool descending,
        Expression<Func<TSource, TResult>> converter,
        CancellationToken cancellationToken = default)
    {
        PageOffset.Validate(pageNumber, pageSize);

        int totalItemCount = await sourceItems.CountAsync(cancellationToken).ConfigureAwait(false);

        if (!PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount))
        {
            return PagedOrderedList<TSource, TKey, TResult>.Create(
                pageNumber,
                pageSize,
                totalItemCount,
                []);
        }

        var currentItems =
            descending
                ? await sourceItems
                    .OrderByDescending(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .Select(converter)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false)
                : await sourceItems
                    .OrderBy(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .Select(converter)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

        return PagedOrderedList<TSource, TKey, TResult>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    #endregion

    #region PaginateAsync 2 -> PagedOrderedList

    public static async Task<IPagedList<T>> PaginateAsync<T, TKey>(
        this IQueryable<T> sourceItems,
        Expression<Func<T, TKey>> orderByKeySelectorExpression,
        bool descending,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        PageOffset.Validate(pageNumber, pageSize);

        int totalItemCount = await sourceItems.CountAsync(cancellationToken).ConfigureAwait(false);

        if (!PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount))
        {
            return PagedOrderedList<T, TKey>.Create(
                pageNumber,
                pageSize,
                totalItemCount,
                []);
        }

        var currentItems =
            descending
                ? await sourceItems
                    .OrderByDescending(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false)
                : await sourceItems
                    .OrderBy(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

        return PagedOrderedList<T, TKey>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    public static async Task<IPagedList<TResult>> PaginateAsync<TSource, TKey, TResult>(
        this IQueryable<TSource> sourceItems,
        Expression<Func<TSource, TKey>> orderByKeySelectorExpression,
        bool descending,
        int pageNumber,
        int pageSize,
        Expression<Func<TSource, TResult>> converter,
        CancellationToken cancellationToken = default)
    {
        PageOffset.Validate(pageNumber, pageSize);

        int totalItemCount = await sourceItems.CountAsync(cancellationToken).ConfigureAwait(false);

        if (!PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount))
        {
            return PagedOrderedList<TSource, TKey, TResult>.Create(
                pageNumber,
                pageSize,
                totalItemCount,
                []);
        }

        var currentItems =
            descending
                ? await sourceItems
                    .OrderByDescending(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .Select(converter)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false)
                : await sourceItems
                    .OrderBy(orderByKeySelectorExpression)
                    .Skip(skipCount)
                    .Take(pageSize)
                    .Select(converter)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

        return PagedOrderedList<TSource, TKey, TResult>.Create(
            pageNumber,
            pageSize,
            totalItemCount,
            currentItems);
    }

    #endregion
}
