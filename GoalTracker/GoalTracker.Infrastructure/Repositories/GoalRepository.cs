using GoalTracker.Core.Interfaces;
using GoalTracker.Core.Entities;
using GoalTracker.Infrastructure.Data;

using Microsoft.EntityFrameworkCore;

namespace GoalTracker.Infrastructure.Repositories
{
    public class GoalRepository : IGoalRepository
    {
        private readonly ApplicationDbContext _context;

        public GoalRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Goal?> GetByIdAsync(Guid id)
        {
            return await _context.Goals
                .Include(g => g.Tasks)
                .FirstOrDefaultAsync(g => g.Id == id);
        }

        public async Task<IEnumerable<Goal>> GetAllAsync()
        {
            return await _context.Goals
                .Include(g => g.Tasks)
                .ToListAsync();
        }

        public async Task<Goal> AddAsync(Goal goal)
        {
            await _context.Goals.AddAsync(goal);
            await _context.SaveChangesAsync();
            return goal;
        }

        public async Task UpdateAsync(Goal goal)
        {
            _context.Goals.Update(goal);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var goal = await GetByIdAsync(id);
            if (goal != null)
            {
                goal.Delete();
                await UpdateAsync(goal);
            }
        }

        public async Task<bool> ExistsAsync(Guid id)
        {
            return await _context.Goals.AnyAsync(g => g.Id == id);
        }
    }
}
