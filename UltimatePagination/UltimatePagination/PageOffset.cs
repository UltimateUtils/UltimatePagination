namespace UltimatePagination;

public static class PageOffset
{
    /// <summary>
    /// Throws when the page number or the page size is less than 1.
    /// Call this before running any query, so invalid values never reach the data source.
    /// </summary>
    public static void Validate(
        int pageNumber,
        int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber), pageNumber, "PageNumber cannot be less than 1.");
        }

        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "PageSize cannot be less than 1.");
        }
    }

    /// <summary>
    /// Computes the number of items to skip for the page without <see cref="int"/> overflow.
    /// Returns false when the page cannot contain any item, so the item query can be skipped.
    /// This includes a page number or a page size less than 1.
    /// </summary>
    public static bool TryGetSkipCount(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        out int skipCount)
    {
        if (pageNumber < 1 || pageSize < 1 || totalItemCount <= 0)
        {
            skipCount = 0;
            return false;
        }

        long skip = ((long)pageNumber - 1) * pageSize;

        if (skip >= totalItemCount)
        {
            skipCount = totalItemCount;
            return false;
        }

        skipCount = (int)skip;
        return true;
    }
}
