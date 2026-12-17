using Microsoft.EntityFrameworkCore;
using TaskFlow.DAL.Common;
using TaskFlow.DAL.Data;
using TaskFlow.DAL.Entities;
using TaskFlow.DAL.Enums;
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

		public Task<PageSlice<TaskItem>> GetPagedAsync(TaskQueryOptions options)
		{
			IQueryable<TaskItem> query = _context.TaskItems
				.AsNoTracking();

			if (options.IsCompleted.HasValue)
			{
				query = query.Where(t =>
					t.IsCompleted == options.IsCompleted.Value);
			}

			var search = options.Search?.Trim();

			if (!string.IsNullOrWhiteSpace(search))
			{
				query = query.Where(t =>
					t.Title.Contains(search) ||
					(t.Description != null &&
					 t.Description.Contains(search)));
			}

			var orderedQuery = options.SortBy switch
			{
				TaskSortField.Title =>
					query.OrderByDirection(t => t.Title, options.Direction),

				TaskSortField.CreatedAt =>
					query.OrderByDirection(t => t.CreatedAt, options.Direction),

				TaskSortField.UpdatedAt =>
					query.OrderByDirection(t => t.UpdatedAt, options.Direction),

				_ => throw new ArgumentOutOfRangeException(nameof(options.SortBy))
			};

			orderedQuery = options.Direction == SortDirection.Asc
				? orderedQuery.ThenBy(t => t.Id)	
				: orderedQuery.ThenByDescending(t => t.Id);

			return orderedQuery.ToPageAsync(
				options.PageNumber,
				options.PageSize
			);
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