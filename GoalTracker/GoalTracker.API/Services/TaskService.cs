using GoalTracker.API.Models;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;

namespace GoalTracker.API.Services
{
    public class TaskService
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IGoalRepository _goalRepository;

        public TaskService(ITaskRepository taskRepository, IGoalRepository goalRepository)
        {
            _taskRepository = taskRepository;
            _goalRepository = goalRepository;
        }

        public async Task<List<TaskResponse>> GetAllTasksAsync()
        {
            var tasks = await _taskRepository.GetAllAsync();
            return tasks.Select(MapToResponse).ToList();
        }

        public async Task<TaskResponse?> GetTaskByIdAsync(Guid id)
        {
            var task = await _taskRepository.GetByIdAsync(id);
            return task == null ? null : MapToResponse(task);
        }

        public async Task<TaskResponse> CreateTaskAsync(CreateTaskRequest request)
        {
            Goal? goal = null;

            if (request.GoalId.HasValue)
            {
                goal = await _goalRepository.GetByIdAsync(request.GoalId.Value);
                if (goal == null)
                {
                    throw new ArgumentException($"Goal ID {request.GoalId} not found");
                }

                if (request.Deadline > goal.Deadline)
                {
                    throw new ArgumentException("Task deadline can not be later then goal deadline");
                }
            }

            var task = TaskItem.Create(request.Title, request.Deadline, request.Description, goal);
            var createdTask = await _taskRepository.AddAsync(task);

            if (goal != null)
            {
                goal.UpdateStatusAuto();
                await _goalRepository.UpdateAsync(goal);
            }

            return MapToResponse(createdTask);
        }

        public async Task<TaskResponse?> UpdateTaskAsync(Guid id, UpdateTaskRequest request)
        {
            var task = await _taskRepository.GetByIdAsync(id);
            if (task == null) return null;

            if (request.GoalId.HasValue && request.GoalId.Value != task.LinkedGoalId)
            {
                if (request.GoalId.Value == Guid.Empty)
                {
                    task.UnlinkFromGoal();
                }
                else
                {
                    var goal = await _goalRepository.GetByIdAsync(request.GoalId.Value);
                    if (goal == null)
                    {
                        throw new ArgumentException($"Goal ID {request.GoalId} not found");
                    }

                    var deadlineToCheck = request.Deadline ?? task.Deadline;
                    if (deadlineToCheck > goal.Deadline)
                    {
                        throw new ArgumentException("Task deadline can not be later then goal deadline");
                    }

                    task.LinkToGoal(goal);
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Title))
                task.UpdateTitle(request.Title);

            if (request.Description != null)
                task.UpdateDescription(request.Description);

            if (request.Deadline.HasValue)
                task.UpdateDeadline(request.Deadline.Value);

            if (request.Status.HasValue)
                task.ChangeStatus(request.Status.Value);

            await _taskRepository.UpdateAsync(task);

            if (task.LinkedGoal != null)
            {
                task.LinkedGoal.UpdateStatusAuto();
                await _goalRepository.UpdateAsync(task.LinkedGoal);
            }

            return MapToResponse(task);
        }

        public async Task<bool> UpdateTaskStatusAsync(Guid id, TrackableEntityStatus status)
        {
            var task = await _taskRepository.GetByIdAsync(id);
            if (task == null)
            {
                return false;
            }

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


            task.Delete();
            await _taskRepository.UpdateAsync(task);

            if (task.LinkedGoal != null)
            {
                task.LinkedGoal.UpdateStatusAuto();
                await _goalRepository.UpdateAsync(task.LinkedGoal);
            }

            return true;
        }

        public async Task<List<TaskResponse>> GetTasksByGoalIdAsync(Guid goalId)
        {
            var tasks = await _taskRepository.GetTasksByGoalIdAsync(goalId);
            return tasks.Select(MapToResponse).ToList();
        }

        private TaskResponse MapToResponse(TaskItem task)
        {
            return new TaskResponse
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status.ToString(),
                Deadline = task.Deadline,
                CreatedAt = task.CreatedAt,
                GoalId = task.LinkedGoalId,
                GoalTitle = task.LinkedGoal?.Title
            };
        }
    }
}
