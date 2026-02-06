using GoalTracker.Core.Interfaces;
using GoalTracker.Core.Entities;
using GoalTracker.Infrastructure.Data;

using Microsoft.EntityFrameworkCore;

namespace GoalTracker.Infrastructure.Repositories
{
    public class TaskItemRepository : ITaskItemRepository
    {
        private readonly ApplicationDbContext _context;

        public TaskItemRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<TaskItem?> GetByIdAsync(Guid id)
        {
            return await _context.Tasks
                .Include(t => t.LinkedGoal)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<IEnumerable<TaskItem>> GetAllAsync()
        {
            return await _context.Tasks
                .Include(t => t.LinkedGoal)
                .ToListAsync();
        }

        public async Task<IEnumerable<TaskItem>> GetTasksByGoalIdAsync(Guid goalId)
        {
            return await _context.Tasks
                .Where(t => t.LinkedGoalId == goalId)
                .Include(t => t.LinkedGoal)
                .ToListAsync();
        }

        public async Task<TaskItem> AddAsync(TaskItem task)
        {
            await _context.Tasks.AddAsync(task);
            await _context.SaveChangesAsync();

            if (task.LinkedGoalId.HasValue)
            {
                var goal = await _context.Goals
                    .Include(g => g.Tasks)
                    .FirstOrDefaultAsync(g => g.Id == task.LinkedGoalId.Value);

                if (goal != null)
                {
                    goal.UpdateStatusAuto();
                    _context.Goals.Update(goal);
                    await _context.SaveChangesAsync();
                }
            }

            return task;
        }

        public async Task UpdateAsync(TaskItem task)
        {
            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();

            if (task.LinkedGoalId.HasValue)
            {
                var goal = await _context.Goals
                    .Include(g => g.Tasks)
                    .FirstOrDefaultAsync(g => g.Id == task.LinkedGoalId.Value);

                if (goal != null)
                {
                    goal.UpdateStatusAuto();
                    _context.Goals.Update(goal);
                    await _context.SaveChangesAsync();
                }
            }
        }

        public async Task DeleteAsync(Guid id)
        {
            var task = await GetByIdAsync(id);
            if (task != null)
            {
                task.Delete();
                await UpdateAsync(task);
            }
        }

        public async Task<bool> ExistsAsync(Guid id)
        {
            return await _context.Tasks.AnyAsync(t => t.Id == id);
        }
    }
}