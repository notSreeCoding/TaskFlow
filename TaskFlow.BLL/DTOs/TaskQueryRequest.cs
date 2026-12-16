using TaskFlow.BLL.DTOs.Common;

namespace TaskFlow.BLL.DTOs
{
    public class TaskQueryRequest : PaginationRequest
    {
        public string? Search { get; set; }
        public bool? IsCompleted { get; set; }
    }
}
