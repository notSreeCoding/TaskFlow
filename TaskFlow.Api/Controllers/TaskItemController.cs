using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Validation.AspNetCore;
using TaskFlow.Api.Common;
using TaskFlow.BLL.DTOs;
using TaskFlow.BLL.DTOs.Common;

namespace TaskFlow.Api.Controllers
{
    [Authorize(AuthenticationSchemes = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)]
    [ApiController]
    [Route("api/tasks")]
    public class TaskItemController : ControllerBase
    {
        private readonly ITaskItemService _service;

        public TaskItemController(
            ITaskItemService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PagedResponse<TaskItemResponse>>>> GetPaged(
            [FromQuery] TaskQueryRequest request)
        {
            var tasks = await _service.GetPagedAsync(request);

            return Ok(ApiResponse<PagedResponse<TaskItemResponse>>
                .Ok(tasks, "Tasks retrieved successfully."));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponse<TaskItemResponse>>> GetById(int id)
        {
            var task = await _service.GetByIdAsync(id);

            if (task is null)
            {
                return NotFound(ApiResponse<TaskItemResponse>
                    .Fail("Task not found."));
            }

            return Ok(ApiResponse<TaskItemResponse>
                .Ok(task, "Task retrieved successfully."));
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<TaskItemResponse>>> Create(
            [FromBody] CreateTaskItemRequest request)
        {
            
            var task = await _service.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = task.Id },
                ApiResponse<TaskItemResponse>
                    .Ok(task, "Task created successfully."));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ApiResponse<TaskItemResponse>>> Update(
            int id,
            [FromBody] UpdateTaskItemRequest request)
        {

            var task = await _service.UpdateAsync(id, request);

            if (task is null)
            {
                return NotFound(ApiResponse<TaskItemResponse>
                    .Fail("Task not found."));
            }

            return Ok(ApiResponse<TaskItemResponse>
                .Ok(task, "Task updated successfully."));
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<ApiResponse<object?>>> Delete(int id)
        {
            var deleted = await _service.DeleteAsync(id);

            if (!deleted)
            {
                return NotFound(ApiResponse<object?>
                    .Fail("Task not found."));
            }

            return Ok(ApiResponse<object?>
                .Ok(null, "Task deleted successfully."));
        }
	}
}