using Microsoft.AspNetCore.Http;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public static class ResponseHeaderHelper
{
    public static IPagedList<T> SettingPaginationHeaders<T>(
        this IPagedList<T> pagedList,
        IHeaderDictionary responseHeaders,
        Action<HeaderOptions>? action = null)
    {
        responseHeaders.SetPaginationHeaders(pagedList, action);

        return pagedList;
    }

    public static void SetPaginationHeaders<T>(
        this IHeaderDictionary responseHeaders,
        IPagedList<T> pagedList,
        Action<HeaderOptions>? action = null)
    {
        ArgumentNullException.ThrowIfNull(responseHeaders);
        ArgumentNullException.ThrowIfNull(pagedList);

        _SetHeaders(
            responseHeaders,
            action,
            pagedList.Count,
            pagedList.TotalItemCount,
            pagedList.TotalPageCount,
            pagedList.PageNumber,
            pagedList.PageSize,
            pagedList.HasPreviousPage,
            pagedList.HasNextPage);
    }

    public static PagedListWrapper<T> SettingPaginationHeaders<T>(
        this PagedListWrapper<T> pagedList,
        IHeaderDictionary responseHeaders,
        Action<HeaderOptions>? action = null)
    {
        responseHeaders.SetPaginationHeaders(pagedList, action);

        return pagedList;
    }

    public static void SetPaginationHeaders<T>(
        this IHeaderDictionary responseHeaders,
        PagedListWrapper<T> pagedList,
        Action<HeaderOptions>? action = null)
    {
        ArgumentNullException.ThrowIfNull(responseHeaders);
        ArgumentNullException.ThrowIfNull(pagedList);
        // Items can be null despite its type, e.g. when deserialized from JSON with "items": null.
        ArgumentNullException.ThrowIfNull(pagedList.Items);

        _SetHeaders(
            responseHeaders,
            action,
            pagedList.Items.Count,
            pagedList.TotalItemCount,
            pagedList.TotalPageCount,
            pagedList.PageNumber,
            pagedList.PageSize,
            pagedList.HasPreviousPage,
            pagedList.HasNextPage);
    }

    /// <summary>
    /// Overwrites existing values, so setting the headers more than once does not duplicate them.
    /// </summary>
    private static void _SetHeaders(
        IHeaderDictionary responseHeaders,
        Action<HeaderOptions>? action,
        int currentCount,
        int totalItemCount,
        int totalPageCount,
        int pageNumber,
        int pageSize,
        bool hasPreviousPage,
        bool hasNextPage)
    {
        var headerOptions = new HeaderOptions();
        action?.Invoke(headerOptions);

        responseHeaders[headerOptions.XCurrentCount] = currentCount.ToString();
        responseHeaders[headerOptions.XTotalCount] = totalItemCount.ToString();
        responseHeaders[headerOptions.XTotalPages] = totalPageCount.ToString();
        responseHeaders[headerOptions.XPageNumber] = pageNumber.ToString();
        responseHeaders[headerOptions.XPageSize] = pageSize.ToString();
        // bool.ToString() yields "True"/"False"; use lowercase so clients can compare against "true"
        responseHeaders[headerOptions.XHasPreviousPage] = hasPreviousPage ? "true" : "false";
        responseHeaders[headerOptions.XHasNextPage] = hasNextPage ? "true" : "false";
    }
}
