using System.Buffers;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using UltimatePagination.Abstraction;

namespace UltimatePagination;

public static class ResponseHeaderHelper
{
    /// <summary>
    /// The characters allowed in a header name (token in RFC 9110)
    /// </summary>
    private static readonly SearchValues<char> HeaderNameChars =
        SearchValues.Create("!#$%&'*+-.^_`|~0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz");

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

        // Check all keys before setting any header, so an invalid key does not leave only some of them set.
        // Header names are case-insensitive.
        var usedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        _ValidateKey(headerOptions.XCurrentCount, usedKeys);
        _ValidateKey(headerOptions.XTotalCount, usedKeys);
        _ValidateKey(headerOptions.XTotalPages, usedKeys);
        _ValidateKey(headerOptions.XPageNumber, usedKeys);
        _ValidateKey(headerOptions.XPageSize, usedKeys);
        _ValidateKey(headerOptions.XHasPreviousPage, usedKeys);
        _ValidateKey(headerOptions.XHasNextPage, usedKeys);

        responseHeaders[headerOptions.XCurrentCount] = currentCount.ToString();
        responseHeaders[headerOptions.XTotalCount] = totalItemCount.ToString();
        responseHeaders[headerOptions.XTotalPages] = totalPageCount.ToString();
        responseHeaders[headerOptions.XPageNumber] = pageNumber.ToString();
        responseHeaders[headerOptions.XPageSize] = pageSize.ToString();
        // bool.ToString() yields "True"/"False"; use lowercase so clients can compare against "true"
        responseHeaders[headerOptions.XHasPreviousPage] = hasPreviousPage ? "true" : "false";
        responseHeaders[headerOptions.XHasNextPage] = hasNextPage ? "true" : "false";
    }

    /// <summary>
    /// Throws when the key is not a valid header name, or when another pagination header already uses it.
    /// </summary>
    private static void _ValidateKey(
        string key,
        HashSet<string> usedKeys,
        [CallerArgumentExpression(nameof(key))] string? paramName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key, paramName);

        if (key.AsSpan().ContainsAnyExcept(HeaderNameChars))
        {
            throw new ArgumentException($"The header key '{key}' contains a character that is not allowed in a header name.", paramName);
        }

        if (!usedKeys.Add(key))
        {
            throw new ArgumentException($"The header key '{key}' is used for more than one pagination header.", paramName);
        }
    }
}
