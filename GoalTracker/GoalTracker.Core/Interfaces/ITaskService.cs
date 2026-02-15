using GoalTracker.Core.Entities;

namespace GoalTracker.Core.Interfaces;

public interface ITaskService
{
    Task<TaskItem?> GetTaskByIdAsync(Guid id);
    Task<IEnumerable<TaskItem>> GetAllTasksAsync();
    Task<TaskItem> CreateTaskAsync(string title, DateTime deadline, string? description, Guid? goalId);
    Task<TaskItem?> UpdateTaskAsync(Guid id, string? title, string? description, DateTime? deadline, Guid? goalId);
    Task<bool> UpdateTaskStatusAsync(Guid id, TrackableEntityStatus status);
    Task<bool> DeleteTaskAsync(Guid id);

    Task<IEnumerable<TaskItem>> GetTasksByGoalIdAsync(Guid goalId);
}