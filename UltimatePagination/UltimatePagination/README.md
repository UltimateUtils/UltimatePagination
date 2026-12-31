# Ultimate Pagination

---

Install the major version that matches your .NET version: 8.x for .NET 8, 9.x for .NET 9, 10.x for .NET 10, and 11.x for .NET 11.

---

## 1. Paginate Helper Methods

Use `.Paginate()` helper methods to get `IPagedList<>` object, which you can return from your endpoint to the caller expecting `IEnumerable<>`.
In addition, it has the following properties so you can set response headers from them.

```text
TotalPageCount: int     -> how many pages you have in total
TotalItemCount: int     -> how many items you have in total
PageNumber: int         -> current page number
PageSize: int           -> current page size
HasPreviousPage: bool   -> true if there is a previous page (false if PageNumber > TotalPageCount)
HasNextPage: bool       -> true if there is a next page (false if PageNumber > TotalPageCount)
```

> **Note:** `pageSize` has no upper limit. If it comes from a request, limit it in your endpoint. Otherwise a caller can load the whole table with a single request (e.g. `?pageSize=2147483647`).
> `pageNumber` and `pageSize` less than 1 throw an `ArgumentOutOfRangeException`, so validate them as well:
>
> ```csharp
> // With [ApiController], values out of range return 400 automatically
> public IEnumerable<StudentDto> Get(
>     [Range(1, int.MaxValue)] int pageNumber = 1,
>     [Range(1, 100)] int pageSize = 20)
> ```

### 1.1 `.Paginate()` methods with `IQueryable<>`

`Paginate` method overloads:

```csharp
queryable.Paginate(pageNumber, pageSize)
queryable.Paginate(pageNumber, pageSize, converter)

queryable.Paginate(orderByKeySelectorExpression, descending, pageNumber, PageSize)
queryable.Paginate(orderByKeySelectorExpression, descending, pageNumber, PageSize, converter)

queryable.Paginate(pageNumber, PageSize, orderByKeySelectorExpression, descending)
queryable.Paginate(pageNumber, PageSize, orderByKeySelectorExpression, descending, converter)
```

`converter` is an argument of type `Expression<Func<TSource, TResult>>` for projection that happens on the DB side, the same as `queryable.Select()`. It is applied to the current page only, so only the columns used in the projection are fetched.
If your conversion cannot be translated to SQL (e.g. a method call like `s => s.ToDto()`), project after paging instead with `.Convert()` (see 1.3):

```csharp
queryable.OrderBy(s => s.Id).Paginate(pageNumber, pageSize).Convert(s => s.ToDto())
```

> **Note:** The overloads without `orderByKeySelectorExpression` do not order anything, so order the source yourself before calling them. Without an `ORDER BY`, the DB does not guarantee the order of the rows, so an item can appear on two pages or on none:
>
> ```csharp
> db.Students.OrderBy(s => s.Id).Paginate(pageNumber, pageSize)
> ```

`orderByKeySelectorExpression` is an argument of type `Expression<Func<TSource, TKey>>` to select the `OrderBy` property. You can use lambda expression for that.

> **Note:** Order by a unique key. If several rows have the same key (e.g. `s => s.Name`), the DB does not guarantee their order, so an item can appear on two pages or on none.
> These overloads take a single key and replace any ordering already applied to the source, so calling `.OrderBy()` before them does not help.
> To order by a non-unique key, order the source yourself with a unique key as the last one, and use the overloads without `orderByKeySelectorExpression`:
>
> ```csharp
> db.Students.OrderBy(s => s.Name).ThenBy(s => s.Id).Paginate(pageNumber, pageSize)
> ```

### 1.2. `.Paginate()` methods with `IEnumerable<>`

`Paginate` method overloads:

```csharp
enumerable.Paginate(pageNumber, pageSize)
enumerable.Paginate(pageNumber, pageSize, converter)

enumerable.Paginate(orderByKeySelector, descending, pageNumber, PageSize)
enumerable.Paginate(orderByKeySelector, descending, pageNumber, PageSize, converter)

enumerable.Paginate(pageNumber, PageSize, orderByKeySelector, descending)
enumerable.Paginate(pageNumber, PageSize, orderByKeySelector, descending, converter)
```

They work almost the same as `IQueryable<>` versions except how `converter` works: here it is a `Func<TSource, TResult>` and the projection runs in memory on the current page items.
If the source is actually an `IQueryable<>` typed as `IEnumerable<>`, the overloads without `orderByKeySelector` still page on the DB side, so only the current page is loaded.

> **Note:** A `Func` converter cannot be translated to SQL. If the source is an `IQueryable<>`, **all columns of the entity are fetched**, even though the overloads without `orderByKeySelector` load only the current page. To fetch only the columns you need, keep the source typed as `IQueryable<>` and pass a lambda expression or an `Expression<Func<TSource, TResult>>` variable.

`orderByKeySelector` is an argument of type `Func<TSource, TKey>`, and the ordering also runs in memory.

> **Note:** A `Func` cannot be translated to SQL. If you order an `IQueryable<>` source through these overloads, **all of its rows are loaded into memory** before ordering. This happens when the source is typed as `IEnumerable<>`, or when the key selector is passed as a `Func` variable:
>
> ```csharp
> IEnumerable<Student> students = db.Students;
> students.Paginate(pageNumber, pageSize, s => s.Name, false);    // loads all rows
>
> Func<Student, string> func = s => s.Name;
> db.Students.Paginate(pageNumber, pageSize, func, false);        // loads all rows
> ```
>
> To order on the DB side, keep the source typed as `IQueryable<>` and pass a lambda expression or an `Expression<Func<TSource, TKey>>` variable:
>
> ```csharp
> db.Students.Paginate(pageNumber, pageSize, s => s.Id, false);   // ORDER BY in SQL
> ```

### 1.3. `.Convert<TSource, TResult>(converter)`

```csharp
pagedList.Convert<StudentEntity, StudentDto>(s => s.ToDto());
```

`.Convert()` method converts `IPagedList<TSource>` to `IPagedList<TResult>` by applying the converter to each item.

### 1.4. `.Wrap()`

`IPagedList<T>` is serialized to JSON as a plain array, so the pagination info is not included in the response body.
If you want it in the body instead of the response headers, use `.Wrap()` to get a `PagedListWrapper<T>` object:

```csharp
return pagedList.Wrap();
```

With the default JSON options of ASP.NET Core, it is serialized as follows:

```json
{
  "totalPageCount": 2,
  "totalItemCount": 3,
  "pageNumber": 1,
  "pageSize": 2,
  "hasPreviousPage": false,
  "hasNextPage": true,
  "items": ["a", "b"]
}
```

A .NET client can deserialize the response body to `PagedListWrapper<T>` as well.


## 2. Response Header Helper for pagination info

You can use `SetPaginationHeaders<T>()` and `SettingPaginationHeaders<T>()` methods to set pagination-related HTTP response headers.

- `Response.Headers` extension method. `SetPaginationHeaders<T>()` is a void method. You need to return pagedList to the endpoint caller.
```csharp
// pagedList -> IPagedList<T> type
Response.Headers.SetPaginationHeaders(pagedList);
```

- `IPagedList<T>` extension method. `SettingPaginationHeaders<T>()` returns pagedList so you can return it to the endpoint caller.
```csharp
var ret = pagedList.SettingPaginationHeaders(Response.Headers);
// ret -> IPagedList<T> type
return ret;
```

Both methods also work with `PagedListWrapper<T>` (see 1.4).

The methods above set the following headers:
```csharp
x-current-count
x-total-count
x-total-pages
x-page-number
x-page-size
x-has-previous-page
x-has-next-page
```

You can optionally pass `Action<HeaderOptions> action` to the methods to modify the headers keys above:
```csharp
Response.Headers
    .SetPaginationHeaders(
        pagedList,
        options =>
        {
            options.XCurrentCount = "new-key-for-x-current-count";
            options.XTotalCount = "new-key-for-x-total-count";
            options.XTotalPages = "new-key-for-x-total-pages";
            options.XPageNumber = "new-key-for-x-page-number";
            options.XPageSize = "new-key-for-x-page-size";
            options.XHasPreviousPage = "new-key-for-x-has-previous-page";
            options.XHasNextPage = "new-key-for-x-has-next-page";
        });
```

You don't have to set all of them. If you miss some, the default keys will be used.

> **Note:** Browser clients calling from another origin cannot read these headers unless your CORS policy exposes them:
>
> ```csharp
> policy.WithExposedHeaders(
>     Constants.XCurrentCount,
>     Constants.XTotalCount,
>     Constants.XTotalPages,
>     Constants.XPageNumber,
>     Constants.XPageSize,
>     Constants.XHasPreviousPage,
>     Constants.XHasNextPage);
> ```
>
> If you changed the header keys, expose your own keys instead.
