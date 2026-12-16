using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Common;
using TaskFlow.BLL.DTOs;

namespace TaskFlow.Api.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    public class TaskItemController : ControllerBase
    {
        private readonly ITaskItemService _service;
        private readonly IValidator<CreateTaskItemRequest> _createValidator;
        private readonly IValidator<UpdateTaskItemRequest> _updateValidator;

        public TaskItemController(
            ITaskItemService service,
            IValidator<CreateTaskItemRequest> createValidator,
            IValidator<UpdateTaskItemRequest> updateValidator)
        {
            _service = service;
            _createValidator = createValidator;
            _updateValidator = updateValidator;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<List<TaskItemResponse>>>> GetAll()
        {
            var tasks = await _service.GetAllAsync();

            return Ok(ApiResponse<List<TaskItemResponse>>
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
            var validation = await _createValidator.ValidateAsync(request);

            if (!validation.IsValid)
            {
                return BadRequest(ApiResponse<TaskItemResponse>
                    .Fail("Validation failed.", validation.ToDictionary()));
            }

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
            var validation = await _updateValidator.ValidateAsync(request);

            if (!validation.IsValid)
            {
                return BadRequest(ApiResponse<TaskItemResponse>
                    .Fail("Validation failed.", validation.ToDictionary()));
            }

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

		[HttpGet("test-error")]
		public IActionResult TestError()
		{
			throw new InvalidOperationException("Testing middleware");
		}
	}
}