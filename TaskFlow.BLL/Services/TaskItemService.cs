using System.Security.AccessControl;
using TaskFlow.BLL.DTOs;
using TaskFlow.BLL.DTOs.Common;
using TaskFlow.DAL.Common;
using TaskFlow.DAL.Entities;
using TaskFlow.DAL.Interfaces;

namespace TaskFlow.BLL.Services
{
    public class TaskItemService : ITaskItemService
    {
        private readonly ITaskItemRepository _repository;
        public TaskItemService(ITaskItemRepository repository)
        {
            _repository = repository;
        }

        public async Task<TaskItemResponse> CreateAsync(CreateTaskItemRequest request)
        {
            var task = new TaskItem
            {
                Title = request.Title,
                Description = request.Description,
                IsCompleted = false
            };

            await _repository.AddAsync(task);
            await _repository.SaveChangesAsync();

            return MapToResponse(task);

        }

        
        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing is null)
            {
                return false;
            }

            _repository.Remove(existing);
            await _repository.SaveChangesAsync();

            return true;
        }

        public async Task<List<TaskItemResponse>> GetAllAsync()
        {
            var tasks = await _repository.GetAllAsync();
            return tasks.Select(MapToResponse).ToList();
        }

        public async Task<PagedResponse<TaskItemResponse>> GetPagedAsync(TaskQueryRequest request)
        {
            var options = new TaskQueryOptions(
                request.PageNumber,
                request.PageSize,
                request.Search,
                request.IsCompleted,
                request.SortBy,
                request.Direction);

            var page = await _repository.GetPagedAsync(options);
            var items = page.Items.Select(MapToResponse).ToList();

            return new PagedResponse<TaskItemResponse>(
                items,
                request.PageNumber,
                request.PageSize,
                page.TotalCount);
        }

        public async Task<TaskItemResponse?> GetByIdAsync(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;
            return MapToResponse(entity);
        }

        public async Task<TaskItemResponse?> UpdateAsync(int id, UpdateTaskItemRequest request)
        {
            var task = await _repository.GetByIdAsync(id);
			if (task is null)
			{
				return null;
			}   
			task.Title = request.Title;
            task.Description = request.Description;
            task.IsCompleted = request.IsCompleted;
            task.UpdatedAt = DateTime.UtcNow;
            await _repository.SaveChangesAsync();
            return MapToResponse(task);
        }

		private static TaskItemResponse MapToResponse(TaskItem task)
		{
			return new TaskItemResponse
			{
				Id = task.Id,
				Title = task.Title,
				Description = task.Description,
				IsCompleted = task.IsCompleted,
				CreatedAt = task.CreatedAt,
				UpdatedAt = task.UpdatedAt
			};
		}

	}
}
