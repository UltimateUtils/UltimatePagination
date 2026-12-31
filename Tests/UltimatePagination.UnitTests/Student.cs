namespace UltimatePagination.UnitTests;

public sealed record Student(int Id, string Name)
{
    /// <summary>
    /// Five students, ordered neither by ID nor by name.
    /// </summary>
    public static readonly IReadOnlyList<Student> Samples =
    [
        new(3, "a"),
        new(1, "c"),
        new(5, "b"),
        new(2, "e"),
        new(4, "d"),
    ];

    public static Student[] WithIds(params int[] ids)
    {
        return ids.Select(id => Samples.Single(s => s.Id == id)).ToArray();
    }
}
