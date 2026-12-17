using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskFlow.DAL.Entities;

namespace TaskFlow.DAL.Data
{
    public class TaskFlowDbContext : IdentityDbContext<ApplicationUser>
    {
        public TaskFlowDbContext(DbContextOptions<TaskFlowDbContext> options) : base(options) { }

		public DbSet<TaskItem> TaskItems => Set<TaskItem>();
	}
}
