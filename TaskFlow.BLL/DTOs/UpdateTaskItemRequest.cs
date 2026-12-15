namespace TaskFlow.BLL.DTOs
{
    public class UpdateTaskItemRequest
    {
        public string Title { get; set; }
        public string? Description { get; set; }
        public bool IsCompleted { get; set; }
    }
}
