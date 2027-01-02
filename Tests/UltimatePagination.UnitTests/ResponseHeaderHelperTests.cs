using System.Text.Json;
using Microsoft.AspNetCore.Http;
using UltimatePagination.Abstraction;

namespace UltimatePagination.UnitTests;

public class ResponseHeaderHelperTests
{
    // The last page, so the number of items differs from the page size.
    private static readonly IPagedList<string> LastPage = PagedList<string>.Create(3, 2, 5, ["e"]);

    private static readonly Dictionary<string, string> LastPageHeaders =
        new()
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
        IPagedList<string> result = LastPage.SettingPaginationHeaders(_headers);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.SameAs(LastPage));
            Assert.That(_GetHeaders(), Is.EquivalentTo(LastPageHeaders));
        }
    }

    [Test]
    public void SettingPaginationHeaders_Wrapper_ReturnsSameObject()
    {
        PagedListWrapper<string> wrapper = LastPage.Wrap();

        PagedListWrapper<string> result = wrapper.SettingPaginationHeaders(_headers);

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
        Dictionary<string, string> expected =
            LastPageHeaders.ToDictionary(header => header.Key[2..], header => header.Value);

        Assert.That(_GetHeaders(), Is.EquivalentTo(expected));
    }

    [Test]
    public void SetPaginationHeaders_SomeCustomKeys_OthersAreDefault()
    {
        _headers.SetPaginationHeaders(LastPage, options => options.XTotalCount = "total");

        Dictionary<string, string> expected = new(LastPageHeaders) { ["total"] = "5" };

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

    [Test]
    public void NullArguments_Throws()
    {
        IHeaderDictionary noHeaders = null!;
        IPagedList<string> noPagedList = null!;
        PagedListWrapper<string> noWrapper = null!;

        using (Assert.EnterMultipleScope())
        {
            _AssertArgumentNull(() => noHeaders.SetPaginationHeaders(LastPage), "responseHeaders");
            _AssertArgumentNull(() => noHeaders.SetPaginationHeaders(LastPage.Wrap()), "responseHeaders");
            _AssertArgumentNull(() => LastPage.SettingPaginationHeaders(noHeaders), "responseHeaders");
            _AssertArgumentNull(() => LastPage.Wrap().SettingPaginationHeaders(noHeaders), "responseHeaders");

            _AssertArgumentNull(() => _headers.SetPaginationHeaders(noPagedList), "pagedList");
            _AssertArgumentNull(() => _headers.SetPaginationHeaders(noWrapper), "pagedList");
            _AssertArgumentNull(() => noPagedList.SettingPaginationHeaders(_headers), "pagedList");
            _AssertArgumentNull(() => noWrapper.SettingPaginationHeaders(_headers), "pagedList");
        }
    }

    // "required" only checks that the property is present, so the deserializer accepts null.
    [Test]
    public void SetPaginationHeaders_WrapperWithNullItems_Throws()
    {
        PagedListWrapper<string> wrapper = JsonSerializer.Deserialize<PagedListWrapper<string>>("{\"Items\": null}")!;

        using (Assert.EnterMultipleScope())
        {
            _AssertArgumentNull(() => _headers.SetPaginationHeaders(wrapper), "pagedList.Items");
            _AssertArgumentNull(() => wrapper.SettingPaginationHeaders(_headers), "pagedList.Items");

            Assert.That(_headers, Is.Empty);
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("page size")]
    [TestCase("page:size")]
    [TestCase("page\r\nsize")]
    [TestCase("페이지")]
    public void SetPaginationHeaders_InvalidKey_ThrowsWithoutSettingHeaders(string? key)
    {
        Dictionary<string, Action<HeaderOptions>> actions =
            new()
            {
                ["XCurrentCount"] = options => options.XCurrentCount = key!,
                ["XTotalCount"] = options => options.XTotalCount = key!,
                ["XTotalPages"] = options => options.XTotalPages = key!,
                ["XPageNumber"] = options => options.XPageNumber = key!,
                ["XPageSize"] = options => options.XPageSize = key!,
                ["XHasPreviousPage"] = options => options.XHasPreviousPage = key!,
                ["XHasNextPage"] = options => options.XHasNextPage = key!,
            };

        using (Assert.EnterMultipleScope())
        {
            foreach ((string name, Action<HeaderOptions> action) in actions)
            {
                Assert.That(
                    () => _headers.SetPaginationHeaders(LastPage, action),
                    Throws
                        .InstanceOf<ArgumentException>()
                        .With.Property(nameof(ArgumentException.ParamName))
                        .EqualTo($"headerOptions.{name}"));

                Assert.That(
                    () => _headers.SetPaginationHeaders(LastPage.Wrap(), action),
                    Throws
                        .InstanceOf<ArgumentException>()
                        .With.Property(nameof(ArgumentException.ParamName))
                        .EqualTo($"headerOptions.{name}"));
            }

            Assert.That(_headers, Is.Empty);
        }
    }

    [TestCase("x-total-count")] // The default key of another header
    [TestCase("X-Total-Count")] // Header names are case-insensitive.
    public void SetPaginationHeaders_DuplicateKey_ThrowsWithoutSettingHeaders(string key)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                () => _headers.SetPaginationHeaders(LastPage, options => options.XPageSize = key),
                Throws
                    .TypeOf<ArgumentException>()
                    .With.Property(nameof(ArgumentException.ParamName))
                    .EqualTo("headerOptions.XPageSize"));

            Assert.That(
                () => _headers.SetPaginationHeaders(LastPage.Wrap(), options => options.XPageSize = key),
                Throws
                    .TypeOf<ArgumentException>()
                    .With.Property(nameof(ArgumentException.ParamName))
                    .EqualTo("headerOptions.XPageSize"));

            Assert.That(_headers, Is.Empty);
        }
    }

    [Test]
    public void SetPaginationHeaders_SwappedDefaultKeys_IsAllowed()
    {
        _headers.SetPaginationHeaders(
            LastPage,
            options => (options.XTotalCount, options.XPageSize) = (options.XPageSize, options.XTotalCount));

        Dictionary<string, string> expected =
            new(LastPageHeaders)
            {
                ["x-page-size"] = "5",
                ["x-total-count"] = "2",
            };

        Assert.That(_GetHeaders(), Is.EquivalentTo(expected));
    }

    [Test]
    public void SetPaginationHeaders_KeyWithAllowedSymbols()
    {
        const string key = "!#$%&'*+-.^_`|~09AZaz";

        _headers.SetPaginationHeaders(LastPage, options => options.XTotalCount = key);

        Assert.That(_headers[key].ToString(), Is.EqualTo("5"));
    }

    #region private

    private static void _AssertArgumentNull(Action action, string paramName)
    {
        Assert.That(
            action,
            Throws
                .TypeOf<ArgumentNullException>()
                .With.Property(nameof(ArgumentException.ParamName))
                .EqualTo(paramName));
    }

    private Dictionary<string, string> _GetHeaders()
    {
        return _headers.ToDictionary(header => header.Key, header => header.Value.ToString());
    }

    #endregion
}
