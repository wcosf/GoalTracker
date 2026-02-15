using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;

namespace GoalTracker.API.Services;

public class GoalService : IGoalService
{
    private readonly IGoalRepository _goalRepository;
    private readonly ITaskRepository _taskRepository;

    public GoalService(IGoalRepository goalRepository, ITaskRepository taskRepository)
    {
        _goalRepository = goalRepository;
        _taskRepository = taskRepository;
    }

    public async Task<IEnumerable<Goal>> GetAllGoalsAsync()
    {
        return await _goalRepository.GetAllAsync();
    }

    public async Task<Goal?> GetGoalByIdAsync(Guid id)
    {
        return await _goalRepository.GetByIdAsync(id);
    }

    public async Task<Goal> CreateGoalAsync(string title, DateTime deadline, string? description)
    {
        var goal = Goal.Create(title, deadline, description);
        return await _goalRepository.AddAsync(goal);
    }

    public async Task<Goal?> UpdateGoalAsync(Guid id, string? title, string? description, DateTime? deadline)
    {
        var goal = await _goalRepository.GetByIdAsync(id);
        if (goal == null) return null;

        if (!string.IsNullOrWhiteSpace(title))
            goal.UpdateTitle(title);

        if (description != null)
            goal.UpdateDescription(description);

        if (deadline.HasValue)
            goal.UpdateDeadline(deadline.Value);

        await _goalRepository.UpdateAsync(goal);
        return goal;
    }

    public async Task<bool> DeleteGoalAsync(Guid id)
    {
        var goal = await _goalRepository.GetByIdAsync(id);
        if (goal == null) return false;

        goal.Delete();
        await _goalRepository.UpdateAsync(goal);
        return true;
    }

    public async Task<IEnumerable<TaskItem>> GetGoalTasksAsync(Guid goalId)
    {
        return await _taskRepository.GetTasksByGoalIdAsync(goalId);
    }

    public async Task UpdateGoalStatusAsync(Goal goal)
    {
        goal.UpdateStatusAuto();
        await _goalRepository.UpdateAsync(goal);
    }

}

