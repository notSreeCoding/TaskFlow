using Microsoft.EntityFrameworkCore;
using TaskFlow.DAL.Common;
using TaskFlow.DAL.Data;
using TaskFlow.DAL.Entities;
using TaskFlow.DAL.Interfaces;

namespace TaskFlow.DAL.Repositories
{
	public class TaskItemRepository : ITaskItemRepository
	{
		private readonly TaskFlowDbContext _context;

		public TaskItemRepository(TaskFlowDbContext context)
		{
			_context = context;
		}

		public async Task AddAsync(TaskItem task)
		{
			await _context.TaskItems.AddAsync(task);
		}

		public Task<List<TaskItem>> GetAllAsync()
		{
			return _context.TaskItems
				.AsNoTracking()
				.ToListAsync();
		}

		public Task<PageSlice<TaskItem>> GetPagedAsync(int pageNumber, int pageSize)
		{
			return _context.TaskItems
				.AsNoTracking()
				.OrderByDescending(t => t.CreatedAt)
				.ThenByDescending(t => t.Id)
				.ToPageAsync(pageNumber, pageSize);
		}

		public Task<TaskItem?> GetByIdAsync(int id)
		{
			return _context.TaskItems.FirstOrDefaultAsync(t => t.Id == id);
		}

		public void Remove(TaskItem task)
		{
			_context.TaskItems.Remove(task);
		}

		public Task<int> SaveChangesAsync()
		{
			return _context.SaveChangesAsync();
		}
	}
}