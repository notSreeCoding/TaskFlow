using System;
using System.Collections.Generic;
using System.Text;

namespace TaskFlow.BLL.DTOs
{
    public class TaskItemResponse
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
