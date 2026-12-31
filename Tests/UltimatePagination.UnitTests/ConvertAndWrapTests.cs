using System.Text.Json;

namespace UltimatePagination.UnitTests;

public class ConvertAndWrapTests
{
    // The defaults of ASP.NET Core
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Test]
    public void Convert_KeepsPaginationInfo()
    {
        var pagedList = PagedList<int>.Create(2, 2, 5, [3, 4]);

        PagedListAssert.IsSecondPage(pagedList.Convert(i => $"#{i}"), "#3", "#4");
    }

    [Test]
    public void Convert_NoItems()
    {
        var converted = PagedList<int>.Create(1, 2, 0, []).Convert(i => i.ToString());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(converted, Is.Empty);
            Assert.That(converted.TotalItemCount, Is.Zero);
        }
    }

    [Test]
    public void Wrap_KeepsPaginationInfo()
    {
        var wrapper = PagedList<string>.Create(2, 2, 5, ["c", "d"]).Wrap();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wrapper.Items, Is.EqualTo(new[] { "c", "d" }));
            Assert.That(wrapper.PageNumber, Is.EqualTo(2));
            Assert.That(wrapper.PageSize, Is.EqualTo(2));
            Assert.That(wrapper.TotalItemCount, Is.EqualTo(5));
            Assert.That(wrapper.TotalPageCount, Is.EqualTo(3));
            Assert.That(wrapper.HasPreviousPage, Is.True);
            Assert.That(wrapper.HasNextPage, Is.True);
        }
    }

    [Test]
    public void PagedList_Json_IsArray()
    {
        var pagedList = PagedList<string>.Create(1, 2, 3, ["a", "b"]);

        Assert.That(JsonSerializer.Serialize(pagedList, JsonOptions), Is.EqualTo("""["a","b"]"""));
    }

    // The example in the README
    [Test]
    public void Wrap_Json()
    {
        var wrapper = PagedList<string>.Create(1, 2, 3, ["a", "b"]).Wrap();

        const string expected =
            """{"totalPageCount":2,"totalItemCount":3,"pageNumber":1,"pageSize":2,"hasPreviousPage":false,"hasNextPage":true,"items":["a","b"]}""";

        Assert.That(JsonSerializer.Serialize(wrapper, JsonOptions), Is.EqualTo(expected));
    }

    [Test]
    public void Wrap_Json_RoundTrip()
    {
        var wrapper = PagedList<string>.Create(2, 2, 5, ["c", "d"]).Wrap();

        string json = JsonSerializer.Serialize(wrapper, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<PagedListWrapper<string>>(json, JsonOptions);

        Assert.That(deserialized, Is.EqualTo(wrapper).UsingPropertiesComparer());
    }
}
