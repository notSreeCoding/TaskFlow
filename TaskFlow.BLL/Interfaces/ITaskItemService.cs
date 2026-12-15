using TaskFlow.BLL.DTOs;

public interface ITaskItemService
{
	Task<List<TaskItemResponse>> GetAllAsync();
	Task<TaskItemResponse?> GetByIdAsync(int id);
	Task<TaskItemResponse> CreateAsync(CreateTaskItemRequest request);
	Task<TaskItemResponse?> UpdateAsync(int id, UpdateTaskItemRequest request);
	Task<bool> DeleteAsync(int id);
}