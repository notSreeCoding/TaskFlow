using TaskFlow.BLL.DTOs;
using TaskFlow.BLL.DTOs.Common;

public interface ITaskItemService
{
	Task<List<TaskItemResponse>> GetAllAsync();
	Task<PagedResponse<TaskItemResponse>> GetPagedAsync(TaskQueryRequest request);
	Task<TaskItemResponse?> GetByIdAsync(int id);
	Task<TaskItemResponse> CreateAsync(CreateTaskItemRequest request);
	Task<TaskItemResponse?> UpdateAsync(int id, UpdateTaskItemRequest request);
	Task<bool> DeleteAsync(int id);
}