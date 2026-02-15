using GoalTracker.Core.Entities;

namespace GoalTracker.Core.Interfaces;

public interface IGoalService
{
    Task<Goal?> GetGoalByIdAsync(Guid id);
    Task<IEnumerable<Goal>> GetAllGoalsAsync();
    Task<Goal> CreateGoalAsync(string title, DateTime deadline, string? description);
    Task<Goal?> UpdateGoalAsync(Guid id, string? title, string? description, DateTime? deadline);
    Task<bool> DeleteGoalAsync(Guid id);

    Task<IEnumerable<TaskItem>> GetGoalTasksAsync(Guid goalId);
    Task UpdateGoalStatusAsync(Goal goal);
}