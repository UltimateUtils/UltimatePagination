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

queryable.Paginate(orderByKeySelectorExpression, descending, pageNumber, pageSize)
queryable.Paginate(orderByKeySelectorExpression, descending, pageNumber, pageSize, converter)

queryable.Paginate(pageNumber, pageSize, orderByKeySelectorExpression, descending)
queryable.Paginate(pageNumber, pageSize, orderByKeySelectorExpression, descending, converter)
```

`converter` is an argument of type `Expression<Func<TSource, TResult>>` for projection that happens on the DB side, the same as `queryable.Select()`. It is applied to the current page only, so only the columns used in the projection are fetched.
If your conversion cannot be translated to SQL (e.g. a method call like `s => s.ToDto()`), project after paging instead with `.Convert()` (see 1.3):

```csharp
queryable.OrderBy(s => s.Id).Paginate(pageNumber, pageSize).Convert(s => s.ToDto())
```

> **Note:** Do not rely on an exception to find such a converter. EF Core usually runs the part that it cannot translate in memory, without any warning:
>
> - If an entity is passed to a method (e.g. `s => ToDto(s)`), **all columns of the current page are fetched**.
> - The converter runs while the data reader is open, so it can fail on some databases if it runs another query (e.g. by lazy loading).
> - If the converter calls an instance method of the class it is written in, EF Core throws an `InvalidOperationException`.
>
> `.Convert()` also fetches all columns, but it runs after the page is loaded, so it does not have the other two problems.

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

enumerable.Paginate(orderByKeySelectorExpression, descending, pageNumber, pageSize)
enumerable.Paginate(orderByKeySelectorExpression, descending, pageNumber, pageSize, converter)

enumerable.Paginate(pageNumber, pageSize, orderByKeySelectorExpression, descending)
enumerable.Paginate(pageNumber, pageSize, orderByKeySelectorExpression, descending, converter)
```

They work almost the same as the `IQueryable<>` versions, except for how `converter` works:

- If the source is actually an `IQueryable<>` typed as `IEnumerable<>`, ordering and paging still happen on the DB side, so only the current page is loaded. Otherwise, they run in memory.
- `converter` is a `Func<TSource, TResult>` that always runs in memory, on the current page items only. It can be any C# code, including a method group (e.g. `ToDto`).
- `orderByKeySelectorExpression` is an `Expression<Func<TSource, TKey>>`, the same as in the `IQueryable<>` versions. For an in-memory source, it is compiled on each call.

> **Note:** A `Func` converter cannot be translated to SQL, so if the source is an `IQueryable<>`, **all columns of the current page are fetched**. This happens when the source is typed as `IEnumerable<>`, or when the converter is passed as a method group or a `Func` variable:
>
> ```csharp
> db.Students.Paginate(pageNumber, pageSize, s => s.Id, false, ToDto)         // fetches all columns of the page
> db.Students.Paginate(pageNumber, pageSize, s => s.Id, false, s => s.Name)   // fetches only Name
> ```
>
> To fetch only the columns you need, keep the source typed as `IQueryable<>` and pass a lambda expression or an `Expression<Func<TSource, TResult>>` variable.

> **Note:** `.AsEnumerable()` does not change the source, so an `IQueryable<>` is still ordered and paged on the DB side after it. To order in memory (e.g. by a key that cannot be translated to SQL), load the rows first with `.ToList()`.

`orderByKeySelectorExpression` is an expression, so a method group, a `Func` variable, or a lambda with a statement body or `?.` does not compile. To use them with an in-memory source, call `.OrderBy()` before paging:

```csharp
list.OrderBy(s => s.Name?.Length).Paginate(pageNumber, pageSize)
```

#### Upgrading from x.1.0

The `converter` of the `IEnumerable<>` versions is a `Func` again, instead of an expression:

- If you pass an `Expression<Func<TSource, TResult>>` variable with a source typed as `IEnumerable<>`, it no longer compiles. Type the source as `IQueryable<>`, or change the type of the variable to `Func<TSource, TResult>`.
- If the source is an `IQueryable<>` typed as `IEnumerable<>`, the converter runs in memory after the page is loaded, so all columns of the page are fetched, and navigation properties used in the converter are not loaded automatically. Type the source as `IQueryable<>` to project on the DB side.

#### Upgrading from a version before x.1.0

The key selector of the `IEnumerable<>` versions used to be a `Func`, which could silently load the whole table when the source was an `IQueryable<>`. If you have a key selector in a `Func` variable, change its type to `Expression<Func<TSource, TKey>>`.

Code that still compiles can behave differently when the source is an `IQueryable<>` typed as `IEnumerable<>`: the ordering runs on the DB side, so strings are ordered by the collation of the DB, and a key that cannot be translated to SQL throws an exception.

### 1.3. `.Convert<TSource, TResult>(converter)`

```csharp
pagedList.Convert<StudentEntity, StudentDto>(s => s.ToDto());
```

`.Convert()` method converts `IPagedList<TSource>` to `IPagedList<TResult>` by applying the converter to each item.
The converter is a `Func<TSource, TResult>` that runs in memory after the page is loaded, so it can be any C# code, including a method group:

```csharp
pagedList.Convert(ToDto);
```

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
