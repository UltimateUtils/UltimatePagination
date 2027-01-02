# Ultimate Pagination for EF Core

---

Install the major version that matches your .NET version: 8.x for .NET 8, 9.x for .NET 9, 10.x for .NET 10, and 11.x for .NET 11.

---

Includes all the features from [`UltimatePagination`](https://www.nuget.org/packages/UltimatePagination) since this package has a reference to it.
Please check the README of the package for details.

---

## Async Pagination with EF

With the reference to the package [EF Core](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore), the async pagination is supported.
You can use `.PaginateAsync()` as follows:

```csharp
queryable.PaginateAsync(pageNumber, pageSize, cancellationToken)
queryable.PaginateAsync(pageNumber, pageSize, converter, cancellationToken)

queryable.PaginateAsync(orderByKeySelectorExpression, descending, pageNumber, pageSize, cancellationToken)
queryable.PaginateAsync(orderByKeySelectorExpression, descending, pageNumber, pageSize, converter, cancellationToken)

queryable.PaginateAsync(pageNumber, pageSize, orderByKeySelectorExpression, descending, cancellationToken)
queryable.PaginateAsync(pageNumber, pageSize, orderByKeySelectorExpression, descending, converter, cancellationToken)
```

> **Note:** `pageSize` has no upper limit. If it comes from a request, limit it in your endpoint. Otherwise a caller can load the whole table with a single request (e.g. `?pageSize=2147483647`).
> `pageNumber` and `pageSize` less than 1 throw an `ArgumentOutOfRangeException`, so validate them as well:
>
> ```csharp
> // With [ApiController], values out of range return 400 automatically
> public async Task<IEnumerable<StudentDto>> Get(
>     [Range(1, int.MaxValue)] int pageNumber = 1,
>     [Range(1, 100)] int pageSize = 20)
> ```

`converter` is an argument of type `Expression<Func<TSource, TResult>>` for projection that happens on the DB side, the same as `queryable.Select()`. It is applied to the current page only, so only the columns used in the projection are fetched.
If your conversion cannot be translated to SQL (e.g. a method call like `s => s.ToDto()`), project after paging instead with `.Convert()` (from `UltimatePagination`):

```csharp
(await queryable.OrderBy(s => s.Id).PaginateAsync(pageNumber, pageSize, cancellationToken)).Convert(s => s.ToDto())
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
> await db.Students.OrderBy(s => s.Id).PaginateAsync(pageNumber, pageSize, cancellationToken)
> ```

`orderByKeySelectorExpression` is an argument of type `Expression<Func<TSource, TKey>>` to select the `OrderBy` property. You can use lambda expression for that.

> **Note:** Order by a unique key. If several rows have the same key (e.g. `s => s.Name`), the DB does not guarantee their order, so an item can appear on two pages or on none.
> These overloads take a single key and replace any ordering already applied to the source, so calling `.OrderBy()` before them does not help.
> To order by a non-unique key, order the source yourself with a unique key as the last one, and use the overloads without `orderByKeySelectorExpression`:
>
> ```csharp
> await db.Students.OrderBy(s => s.Name).ThenBy(s => s.Id).PaginateAsync(pageNumber, pageSize, cancellationToken)
> ```
