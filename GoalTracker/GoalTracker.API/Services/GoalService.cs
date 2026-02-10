using GoalTracker.API.Models;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;

namespace GoalTracker.API.Services
{
    public class GoalService
    {
        private readonly IGoalRepository _goalRepository;
        private readonly ITaskRepository _taskRepository;

        public GoalService(IGoalRepository goalRepository, ITaskRepository taskRepository)
        {
            _goalRepository = goalRepository;
            _taskRepository = taskRepository;
        }

        public async Task<List<GoalResponse>> GetAllGoalsAsync()
        {
            var goals = await _goalRepository.GetAllAsync();
            return goals.Select(MapToResponse).ToList();
        }

        public async Task<GoalResponse?> GetGoalByIdAsync(Guid id)
        {
            var goal = await _goalRepository.GetByIdAsync(id);
            return goal == null ? null : MapToResponse(goal);
        }

        public async Task<GoalResponse> CreateGoalAsync(CreateGoalsRequest request)
        {
            if (request.DeadLine <= DateTime.UtcNow)
            {
                throw new ArgumentException("Deadline must be in future");
            }

            var goal = Goal.Create(request.Title, request.DeadLine, request.Description);
            var createdGoal = await _goalRepository.AddAsync(goal);

            return MapToResponse(createdGoal);
        }

        public async Task<GoalResponse?> UpdateGoalAsync(Guid id, UpdateGoalRequest request)
        {
            var goal = await _goalRepository.GetByIdAsync(id);
            if (goal == null) return null;

            if (!string.IsNullOrWhiteSpace(request.Title))
                goal.UpdateTitle(request.Title);

            if (request.Description != null)
                goal.UpdateDescription(request.Description);

            if (request.Deadline.HasValue)
                goal.UpdateDeadline(request.Deadline.Value);

            await _goalRepository.UpdateAsync(goal);
            return MapToResponse(goal);
        }

        public async Task<bool> DeleteGoalAsync(Guid id)
        {
            var goal = await _goalRepository.GetByIdAsync(id);
            if (goal == null) return false;

            goal.Delete();
            await _goalRepository.UpdateAsync(goal);
            return true;
        }

        public async Task<List<TaskResponse>> GetGoalTasksAsync(Guid goalId)
        {
            var tasks = await _taskRepository.GetTasksByGoalIdAsync(goalId);
            return tasks.Select(MapToTaskResponse).ToList();
        }

        private GoalResponse MapToResponse(Goal goal)
        {
            var tasks = goal.Tasks ?? new List<TaskItem>();

            return new GoalResponse
            {
                Id = goal.Id,
                Title = goal.Title,
                Description = goal.Description,
                Status = goal.Status.ToString(),
                Progress = goal.Progress,
                Deadline = goal.Deadline,
                CreatedAt = goal.CreatedAt,
                Tasks = tasks.Select(t => new TaskShortResponse
                {
                    Id = t.Id,
                    Title = t.Title,
                    Status = t.Status.ToString(),
                    Deadline = t.Deadline
                }).ToList(),
                TotalTasks = tasks.Count,
                CompletedTasks = tasks.Count(t => t.Status == TrackableEntityStatus.Completed)
            };
        }

        private TaskResponse MapToTaskResponse(TaskItem task)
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
