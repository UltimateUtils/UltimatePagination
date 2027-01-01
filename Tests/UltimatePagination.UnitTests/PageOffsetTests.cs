namespace UltimatePagination.UnitTests;

public class PageOffsetTests
{
    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MinValue)]
    public void Validate_PageNumberLessThan1_Throws(int pageNumber)
    {
        Assert.That(
            () => PageOffset.Validate(pageNumber, 1),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo("pageNumber"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MinValue)]
    public void Validate_PageSizeLessThan1_Throws(int pageSize)
    {
        Assert.That(
            () => PageOffset.Validate(1, pageSize),
            Throws.TypeOf<ArgumentOutOfRangeException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo("pageSize"));
    }

    [TestCase(1, 1)]
    [TestCase(int.MaxValue, int.MaxValue)]
    public void Validate_ValidValues_DoesNotThrow(int pageNumber, int pageSize)
    {
        Assert.That(() => PageOffset.Validate(pageNumber, pageSize), Throws.Nothing);
    }

    [TestCase(1, 10, 25, 0)]
    [TestCase(2, 10, 25, 10)]
    [TestCase(3, 10, 25, 20)]
    [TestCase(2, 10, 11, 10)]
    [TestCase(1, int.MaxValue, 1, 0)]
    [TestCase(int.MaxValue, 1, int.MaxValue, int.MaxValue - 1)]
    public void TryGetSkipCount_PageWithItems(int pageNumber, int pageSize, int totalItemCount, int expected)
    {
        bool result = PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.True);
            Assert.That(skipCount, Is.EqualTo(expected));
        }
    }

    [TestCase(2, 10, 10)] // Right after the last page
    [TestCase(4, 10, 25)]
    [TestCase(3, int.MaxValue, 5)] // The offset does not fit in an int.
    [TestCase(int.MaxValue, int.MaxValue, int.MaxValue)]
    public void TryGetSkipCount_PageAfterLast_ReturnsFalse(int pageNumber, int pageSize, int totalItemCount)
    {
        bool result = PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.False);
            Assert.That(skipCount, Is.EqualTo(totalItemCount));
        }
    }

    [TestCase(1, 10, 0)]
    [TestCase(1, 10, -1)]
    [TestCase(0, 10, 10)]
    [TestCase(1, 0, 10)]
    [TestCase(1, -5, 10)]
    [TestCase(0, -5, 10)] // The product of the two negative factors is positive.
    [TestCase(int.MinValue, int.MinValue, int.MaxValue)]
    public void TryGetSkipCount_NoItemsOrInvalidPage_ReturnsFalse(int pageNumber, int pageSize, int totalItemCount)
    {
        bool result = PageOffset.TryGetSkipCount(pageNumber, pageSize, totalItemCount, out int skipCount);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.False);
            Assert.That(skipCount, Is.Zero);
        }
    }
}
