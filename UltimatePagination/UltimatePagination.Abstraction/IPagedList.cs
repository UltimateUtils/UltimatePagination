namespace UltimatePagination.Abstraction;

public interface IPagedList<out T> : IReadOnlyList<T>
{
    /// <summary>
    /// Total number of pages
    /// </summary>
    public int TotalPageCount { get; }

    /// <summary>
    /// Total number of items across all pages
    /// </summary>
    public int TotalItemCount { get; }

    /// <summary>
    /// 1-based index of the page
    /// </summary>
    public int PageNumber { get; }

    /// <summary>
    /// Maximum number of items per page
    /// </summary>
    public int PageSize { get; }

    /// <summary>
    /// Returns true if the page is not the first page.
    /// Always false when the page number is greater than the total number of pages.
    /// </summary>
    public bool HasPreviousPage { get; }

    /// <summary>
    /// Returns true if the page is not the last page.
    /// Always false when the page number is greater than the total number of pages.
    /// </summary>
    public bool HasNextPage { get; }
}
