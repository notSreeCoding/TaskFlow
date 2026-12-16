using TaskFlow.DAL.Common;
using TaskFlow.DAL.Entities;

namespace TaskFlow.DAL.Interfaces
{
    public interface ITaskItemRepository
    {
        Task<List<TaskItem>> GetAllAsync();
        Task<PageSlice<TaskItem>> GetPagedAsync(int pageNumber, int pageSize);
        Task<TaskItem?> GetByIdAsync(int id);
        Task AddAsync(TaskItem task);
        void Remove(TaskItem task);
        Task<int> SaveChangesAsync();
    }
}
