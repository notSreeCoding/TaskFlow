using TaskFlow.DAL.Entities;

namespace TaskFlow.DAL.Interfaces
{
    public interface ITaskItemRepository
    {
        Task<List<TaskItem>> GetAllAsync();
        Task<TaskItem?> GetByIdAsync(int id);
        Task AddAsync(TaskItem task);
        void Remove(TaskItem task);
        Task<int> SaveChangesAsync();
    }
}
