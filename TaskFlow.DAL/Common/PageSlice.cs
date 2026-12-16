namespace TaskFlow.DAL.Common
{
    public record PageSlice<T>(
        IReadOnlyList<T> Items,
        int TotalCount
    );
}
