using TaskFlow.BLL.DTOs.Common;
using TaskFlow.DAL.Enums;

namespace TaskFlow.BLL.DTOs
{
    public class TaskQueryRequest : PaginationRequest
    {
        public string? Search { get; set; }
        public bool? IsCompleted { get; set; }
        public TaskSortField SortBy { get; set; }
        public SortDirection Direction { get; set; } = SortDirection.Desc;  
    }
}
