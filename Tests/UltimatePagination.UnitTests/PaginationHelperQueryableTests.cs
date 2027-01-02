using System.Linq.Expressions;
using UltimatePagination.Abstraction;

namespace UltimatePagination.UnitTests;

public class PaginationHelperQueryableTests
{
    private static IQueryable<Student> Students => Student.Samples.AsQueryable();

    [Test]
    public void Paginate_KeepsSourceOrder()
    {
        PagedListAssert.IsSecondPage(Students.Paginate(2, 2), Student.WithIds(5, 2));
    }

    [Test]
    public void Paginate_Converter()
    {
        PagedListAssert.IsSecondPage(Students.Paginate(2, 2, s => s.Name), "b", "e");
    }

    [TestCase(false, new[] { 3, 4 })]
    [TestCase(true, new[] { 3, 2 })]
    public void Paginate_Ordered(bool descending, int[] expectedIds)
    {
        Student[] expected = Student.WithIds(expectedIds);

        using (Assert.EnterMultipleScope())
        {
            PagedListAssert.IsSecondPage(Students.Paginate(2, 2, s => s.Id, descending), expected);
            PagedListAssert.IsSecondPage(Students.Paginate(s => s.Id, descending, 2, 2), expected);
        }
    }

    [TestCase(false, new[] { "a", "d" })]
    [TestCase(true, new[] { "a", "e" })]
    public void Paginate_Ordered_Converter(bool descending, string[] expected)
    {
        using (Assert.EnterMultipleScope())
        {
            PagedListAssert.IsSecondPage(Students.Paginate(2, 2, s => s.Id, descending, s => s.Name), expected);
            PagedListAssert.IsSecondPage(Students.Paginate(s => s.Id, descending, 2, 2, s => s.Name), expected);
        }
    }

    [Test]
    public void Paginate_LastPage_HasRemainingItems()
    {
        IPagedList<Student> pagedList = Students.Paginate(3, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pagedList, Is.EqualTo(Student.WithIds(4)));
            Assert.That(pagedList.HasPreviousPage, Is.True);
            Assert.That(pagedList.HasNextPage, Is.False);
        }
    }

    [TestCase(4, 2)]
    [TestCase(int.MaxValue, int.MaxValue)]
    public void Paginate_AfterLastPage_IsEmpty(int pageNumber, int pageSize)
    {
        using (Assert.EnterMultipleScope())
        {
            foreach (Func<IQueryable<Student>, int, int, IPagedList<object>> paginate in Overloads)
            {
                IPagedList<object> pagedList = paginate(Students, pageNumber, pageSize);

                Assert.That(pagedList, Is.Empty);
                Assert.That(pagedList.TotalItemCount, Is.EqualTo(5));
                Assert.That(pagedList.PageNumber, Is.EqualTo(pageNumber));
            }
        }
    }

    [Test]
    public void Paginate_NoItems_IsEmpty()
    {
        using (Assert.EnterMultipleScope())
        {
            foreach (Func<IQueryable<Student>, int, int, IPagedList<object>> paginate in Overloads)
            {
                IPagedList<object> pagedList = paginate(Enumerable.Empty<Student>().AsQueryable(), 1, 2);

                Assert.That(pagedList, Is.Empty);
                Assert.That(pagedList.TotalItemCount, Is.Zero);
                Assert.That(pagedList.TotalPageCount, Is.Zero);
            }
        }
    }

    [TestCase(0, 1, "pageNumber")]
    [TestCase(1, 0, "pageSize")]
    public void Paginate_InvalidArguments_ThrowsWithoutReadingSource(int pageNumber, int pageSize, string paramName)
    {
        int readCount = 0;

        using (Assert.EnterMultipleScope())
        {
            foreach (Func<IQueryable<Student>, int, int, IPagedList<object>> paginate in Overloads)
            {
                Assert.That(
                    () => paginate(_readStudents().AsQueryable(), pageNumber, pageSize),
                    Throws.TypeOf<ArgumentOutOfRangeException>()
                        .With.Property(nameof(ArgumentException.ParamName)).EqualTo(paramName));
            }

            Assert.That(readCount, Is.Zero);
        }

        return;

        IEnumerable<Student> _readStudents()
        {
            readCount++;
            yield return new Student(1, "a");
        }
    }

    // Page 9 is after the last page, where the converter and the key selector are not used.
    [TestCase(1)]
    [TestCase(9)]
    public void Paginate_NullArguments_Throws(int pageNumber)
    {
        IQueryable<Student> noSource = null!;
        Expression<Func<Student, int>> noKey = null!;
        Expression<Func<Student, string>> noConverter = null!;

        using (Assert.EnterMultipleScope())
        {
            foreach (Func<IQueryable<Student>, int, int, IPagedList<object>> paginate in Overloads)
            {
                _AssertArgumentNull(() => paginate(noSource, pageNumber, 2), "sourceItems");
            }

            _AssertArgumentNull(() => Students.Paginate(pageNumber, 2, noConverter), "converter");
            _AssertArgumentNull(() => Students.Paginate(pageNumber, 2, s => s.Id, false, noConverter), "converter");
            _AssertArgumentNull(() => Students.Paginate(s => s.Id, false, pageNumber, 2, noConverter), "converter");

            _AssertArgumentNull(() => Students.Paginate(pageNumber, 2, noKey, false), "orderByKeySelectorExpression");
            _AssertArgumentNull(() => Students.Paginate(pageNumber, 2, noKey, false, s => s.Name), "orderByKeySelectorExpression");
            _AssertArgumentNull(() => Students.Paginate(noKey, false, pageNumber, 2), "orderByKeySelectorExpression");
            _AssertArgumentNull(() => Students.Paginate(noKey, false, pageNumber, 2, s => s.Name), "orderByKeySelectorExpression");
        }
    }

    #region private

    private static void _AssertArgumentNull(Func<object> action, string paramName)
    {
        Assert.That(
            () => action(),
            Throws.TypeOf<ArgumentNullException>()
                .With.Property(nameof(ArgumentException.ParamName)).EqualTo(paramName));
    }

    // All overloads, with the results converted to the same type.
    private static readonly Func<IQueryable<Student>, int, int, IPagedList<object>>[] Overloads =
    [
        (source, pageNumber, pageSize) => source.Paginate(pageNumber, pageSize),
        (source, pageNumber, pageSize) => source.Paginate(pageNumber, pageSize, s => s.Name),
        (source, pageNumber, pageSize) => source.Paginate(pageNumber, pageSize, s => s.Id, false),
        (source, pageNumber, pageSize) => source.Paginate(pageNumber, pageSize, s => s.Id, false, s => s.Name),
        (source, pageNumber, pageSize) => source.Paginate(s => s.Id, false, pageNumber, pageSize),
        (source, pageNumber, pageSize) => source.Paginate(s => s.Id, false, pageNumber, pageSize, s => s.Name),
    ];

    #endregion
}
