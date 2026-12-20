namespace UltimatePagination;

public static class PageOffset
{
    /// <summary>
    /// Computes the number of items to skip for the page without <see cref="int"/> overflow.
    /// Returns false when the page cannot contain any item, so the item query can be skipped.
    /// </summary>
    public static bool TryGetSkipCount(
        int pageNumber,
        int pageSize,
        int totalItemCount,
        out int skipCount)
    {
        if (totalItemCount <= 0)
        {
            skipCount = 0;
            return false;
        }

        long skip = ((long)pageNumber - 1) * pageSize;

        if (skip < 0)
        {
            skipCount = 0;
            return false;
        }

        if (skip >= totalItemCount)
        {
            skipCount = totalItemCount;
            return false;
        }

        skipCount = (int)skip;
        return true;
    }
}
