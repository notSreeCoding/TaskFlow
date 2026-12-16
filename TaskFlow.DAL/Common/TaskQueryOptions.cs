namespace TaskFlow.DAL.Common
{
    public record TaskQueryOptions(
        int PageNumber,
        int PageSize,
        string? Search,
        bool? IsCompleted
    );
}
