using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;

namespace GoalTracker.API.Services;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;
    private readonly IGoalRepository _goalRepository;

    public TaskService(ITaskRepository taskRepository, IGoalRepository goalRepository)
    {
        _taskRepository = taskRepository;
        _goalRepository = goalRepository;
    }

    public async Task<IEnumerable<TaskItem>> GetAllTasksAsync()
    {
        return await _taskRepository.GetAllAsync();
    }

    public async Task<TaskItem?> GetTaskByIdAsync(Guid id)
    {
        return await _taskRepository.GetByIdAsync(id);
    }

    public async Task<TaskItem> CreateTaskAsync(string title, DateTime deadline, string? description, Guid? goalId)
    {
        Goal? goal = null;

        if (goalId.HasValue)
        {
            goal = await _goalRepository.GetByIdAsync(goalId.Value);
            if (goal == null)
                throw new ArgumentException($"Goal ID {goalId} not found");
        }

        var task = TaskItem.Create(title, deadline, description, goal);
        return await _taskRepository.AddAsync(task);
    }

    public async Task<TaskItem?> UpdateTaskAsync(Guid id, string? title, string? description, DateTime? deadline, Guid? goalId)
    {
        var task = await _taskRepository.GetByIdAsync(id);
        if (task == null) return null;

        if (goalId.HasValue && goalId.Value != task.LinkedGoalId)
        {
            if (goalId.Value == Guid.Empty)
            {
                task.UnlinkFromGoal();
            }
            else
            {
                var goal = await _goalRepository.GetByIdAsync(goalId.Value);
                if (goal == null)
                    throw new ArgumentException($"Goal ID {goalId.Value} not found");

                var deadlineToCheck = task.Deadline;
                if (deadlineToCheck > goal.Deadline)
                    throw new ArgumentException("Task deadline cannot be later than goal deadline");

                task.LinkToGoal(goal);
            }
        }

        if (!string.IsNullOrWhiteSpace(title))
            task.UpdateTitle(title);

        if (description != null)
            task.UpdateDescription(description);

        if (deadline.HasValue)
            task.UpdateDeadline(deadline.Value);

        await _taskRepository.UpdateAsync(task);
        return task;
    }

    public async Task<bool> UpdateTaskStatusAsync(Guid id, TrackableEntityStatus status)
    {
        var task = await _taskRepository.GetByIdAsync(id);
        if (task == null) return false;

        task.ChangeStatus(status);
        await _taskRepository.UpdateAsync(task);

        if (task.LinkedGoal != null)
        {
            task.LinkedGoal.UpdateStatusAuto();
            await _goalRepository.UpdateAsync(task.LinkedGoal);
        }

        return true;
    }

    public async Task<bool> DeleteTaskAsync(Guid id)
    {
        var task = await _taskRepository.GetByIdAsync(id);
        if (task == null)
        {
            return false;
        }

        var linkedGoal = task.LinkedGoal;

        task.Delete();
        await _taskRepository.UpdateAsync(task);

        if (linkedGoal != null)
        {
            linkedGoal.UpdateStatusAuto();
            await _goalRepository.UpdateAsync(linkedGoal);
        }

        return true;
    }

    public async Task<IEnumerable<TaskItem>> GetTasksByGoalIdAsync(Guid goalId)
    {
        return await _taskRepository.GetTasksByGoalIdAsync(goalId);
    }
}

