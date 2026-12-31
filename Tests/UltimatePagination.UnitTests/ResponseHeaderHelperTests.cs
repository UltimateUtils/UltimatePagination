using Microsoft.AspNetCore.Http;
using UltimatePagination.Abstraction;

namespace UltimatePagination.UnitTests;

public class ResponseHeaderHelperTests
{
    // The last page, so the number of items differs from the page size.
    private static readonly IPagedList<string> LastPage = PagedList<string>.Create(3, 2, 5, ["e"]);

    private static readonly Dictionary<string, string> LastPageHeaders = new()
    {
        ["x-current-count"] = "1",
        ["x-total-count"] = "5",
        ["x-total-pages"] = "3",
        ["x-page-number"] = "3",
        ["x-page-size"] = "2",
        ["x-has-previous-page"] = "true",
        ["x-has-next-page"] = "false",
    };

    private HeaderDictionary _headers = null!;

    [SetUp]
    public void SetUp()
    {
        _headers = new HeaderDictionary();
    }

    [Test]
    public void SetPaginationHeaders_PagedList()
    {
        _headers.SetPaginationHeaders(LastPage);

        Assert.That(_GetHeaders(), Is.EquivalentTo(LastPageHeaders));
    }

    [Test]
    public void SetPaginationHeaders_Wrapper()
    {
        _headers.SetPaginationHeaders(LastPage.Wrap());

        Assert.That(_GetHeaders(), Is.EquivalentTo(LastPageHeaders));
    }

    [Test]
    public void SettingPaginationHeaders_PagedList_ReturnsSameObject()
    {
        var result = LastPage.SettingPaginationHeaders(_headers);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(LastPage));
            Assert.That(_GetHeaders(), Is.EquivalentTo(LastPageHeaders));
        }
    }

    [Test]
    public void SettingPaginationHeaders_Wrapper_ReturnsSameObject()
    {
        var wrapper = LastPage.Wrap();

        var result = wrapper.SettingPaginationHeaders(_headers);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(wrapper));
            Assert.That(_GetHeaders(), Is.EquivalentTo(LastPageHeaders));
        }
    }

    [Test]
    public void SetPaginationHeaders_CustomKeys()
    {
        _headers.SetPaginationHeaders(
            LastPage,
            options =>
            {
                options.XCurrentCount = "current-count";
                options.XTotalCount = "total-count";
                options.XTotalPages = "total-pages";
                options.XPageNumber = "page-number";
                options.XPageSize = "page-size";
                options.XHasPreviousPage = "has-previous-page";
                options.XHasNextPage = "has-next-page";
            });

        // The same headers without "x-"
        var expected = LastPageHeaders.ToDictionary(header => header.Key[2..], header => header.Value);
        Assert.That(_GetHeaders(), Is.EquivalentTo(expected));
    }

    [Test]
    public void SetPaginationHeaders_SomeCustomKeys_OthersAreDefault()
    {
        _headers.SetPaginationHeaders(LastPage, options => options.XTotalCount = "total");

        var expected = new Dictionary<string, string>(LastPageHeaders) { ["total"] = "5" };
        expected.Remove("x-total-count");
        Assert.That(_GetHeaders(), Is.EquivalentTo(expected));
    }

    [Test]
    public void SetPaginationHeaders_Twice_Overwrites()
    {
        _headers.SetPaginationHeaders(PagedList<string>.Create(1, 10, 20, []));
        _headers.SetPaginationHeaders(LastPage);

        Assert.That(_GetHeaders(), Is.EquivalentTo(LastPageHeaders));
    }

    [Test]
    public void SetPaginationHeaders_KeepsOtherHeaders()
    {
        _headers["other"] = "value";

        _headers.SetPaginationHeaders(LastPage);

        Assert.That(_headers["other"].ToString(), Is.EqualTo("value"));
    }

    #region private

    private Dictionary<string, string> _GetHeaders()
    {
        return _headers.ToDictionary(header => header.Key, header => header.Value.ToString());
    }

    #endregion
}
