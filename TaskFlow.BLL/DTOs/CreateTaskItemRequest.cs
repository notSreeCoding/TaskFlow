using System;
using System.Collections.Generic;
using System.Text;

namespace TaskFlow.BLL.DTOs
{
    public class CreateTaskItemRequest
    {
        public string Title { get; set; } = String.Empty;
        public string? Description { get; set; }
    }
}
