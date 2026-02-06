using GoalTracker.Core.Entities;

namespace GoalTracker.Core.Interfaces
{
    public interface IGoalRepository
    {
        Task<Goal?> GetByIdAsync(Guid id);
        Task<IEnumerable<Goal>> GetAllAsync();
        Task<Goal> AddAsync(Goal goal);
        Task UpdateAsync(Goal goal);
        Task DeleteAsync(Guid id);
        Task<bool> ExistsAsync(Guid id);
    }
}
