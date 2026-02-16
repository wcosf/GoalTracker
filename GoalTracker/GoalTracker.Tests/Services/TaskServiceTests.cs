using GoalTracker.API.Models;
using GoalTracker.API.Services;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;
using Moq;

namespace GoalTracker.Tests.UnitTests.Services;

public class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _taskRepoMock;
    private readonly Mock<IGoalRepository> _goalRepoMock;
    private readonly TaskService _taskService;

    public TaskServiceTests()
    {
        _taskRepoMock = new Mock<ITaskRepository>();
        _goalRepoMock = new Mock<IGoalRepository>();
        _taskService = new TaskService(_taskRepoMock.Object, _goalRepoMock.Object);
    }

    [Fact]
    public async Task GetAllTasksAsync_ReturnsAllTasks()
    {
        var tasks = new List<TaskItem>
        {
            TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3)),
            TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5))
        };

        _taskRepoMock
            .Setup(repo => repo.GetAllAsync())
            .ReturnsAsync(tasks);

        var result = await _taskService.GetAllTasksAsync();

        Assert.Equal(2, result.Count());
        Assert.Equal(tasks[0].Title, result.First().Title);
        Assert.Equal(tasks[1].Title, result.Last().Title);

        _taskRepoMock.Verify(repo => repo.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetTaskByIdAsync_TaskExists_ReturnsTaskResponse()
    {
        var taskId = Guid.NewGuid();
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(task, taskId);

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync(task);

        var result = await _taskService.GetTaskByIdAsync(taskId);

        Assert.NotNull(result);
        Assert.Equal(taskId, result.Id);
        Assert.Equal(task.Title, result.Title);
        Assert.Equal(task.Deadline, result.Deadline);

        _taskRepoMock.Verify(repo => repo.GetByIdAsync(taskId), Times.Once);
    }

    [Fact]
    public async Task CreateTaskAsync_WithoutGoal_CreatesIndependentTask()
    {
        var title = "Independent Task";
        var deadline = DateTime.UtcNow.AddDays(7);
        var description = "No goal";

        _taskRepoMock
            .Setup(repo => repo.AddAsync(It.IsAny<TaskItem>()))
            .ReturnsAsync((TaskItem t) => t);

        var result = await _taskService.CreateTaskAsync(title, deadline, description, null);

        Assert.NotNull(result);
        Assert.Equal(title, result.Title);
        Assert.Equal(deadline, result.Deadline);
        Assert.Equal(description, result.Description);
        Assert.Null(result.LinkedGoalId);
        Assert.Equal(TrackableEntityStatus.NotStarted, result.Status);

        _taskRepoMock.Verify(repo => repo.AddAsync(It.IsAny<TaskItem>()), Times.Once);
    }

    [Fact]
    public async Task CreateTaskAsync_WithValidGoal_CreatesLinkedTask()
    {
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        var title = "Task for Goal";
        var deadline = DateTime.UtcNow.AddDays(5);
        var description = "Linked task";

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync(goal);

        _taskRepoMock
            .Setup(repo => repo.AddAsync(It.IsAny<TaskItem>()))
            .ReturnsAsync((TaskItem t) => t);

        var result = await _taskService.CreateTaskAsync(title, deadline, description, goalId);

        Assert.NotNull(result);
        Assert.Equal(title, result.Title);
        Assert.Equal(deadline, result.Deadline);
        Assert.Equal(description, result.Description);
        Assert.Equal(goalId, result.LinkedGoalId);
        Assert.Equal(goal, result.LinkedGoal);

        _goalRepoMock.Verify(repo => repo.GetByIdAsync(goalId), Times.Once);
        _taskRepoMock.Verify(repo => repo.AddAsync(It.IsAny<TaskItem>()), Times.Once);
    }

    [Fact]
    public async Task CreateTaskAsync_WithInvalidGoal_ThrowsException()
    {
        var goalId = Guid.NewGuid();
        var title = "Task";
        var deadline = DateTime.UtcNow.AddDays(5);

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync((Goal?)null);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _taskService.CreateTaskAsync(title, deadline, null, goalId));
        Assert.Equal($"Goal ID {goalId} not found", exception.Message);
    }

    [Fact]
    public async Task CreateTaskAsync_WithDeadlineAfterGoal_ThrowsException()
    {
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(5));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        var taskDeadline = DateTime.UtcNow.AddDays(10);

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync(goal);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _taskService.CreateTaskAsync("Task", taskDeadline, null, goalId));
        Assert.Equal("Task deadline can not be later then goal deadline", exception.Message);
    }

    [Fact]
    public async Task UpdateTaskAsync_TaskNotFound_ReturnsNull()
    {
        var taskId = Guid.NewGuid();

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync((TaskItem?)null);

        var result = await _taskService.UpdateTaskAsync(taskId, "Updated Title", null, null, null);

        Assert.Null(result);
        _taskRepoMock.Verify(repo => repo.GetByIdAsync(taskId), Times.Once);
        _taskRepoMock.Verify(repo => repo.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task UpdateTaskAsync_LinkToNewGoal_LinksSuccessfully()
    {
        var taskId = Guid.NewGuid();
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(task, taskId);

        var request = new UpdateTaskRequest
        {
            GoalId = goalId
        };

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync(task);

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync(goal);

        _taskRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<TaskItem>()))
            .Returns(Task.CompletedTask);

        _goalRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<Goal>()))
            .Returns(Task.CompletedTask);

        var result = await _taskService.UpdateTaskAsync(taskId, null, null, null, goalId);

        Assert.NotNull(result);
        Assert.Equal(goalId, task.LinkedGoalId);
        Assert.Equal(goalId, result.LinkedGoalId);
        Assert.Equal(goal, task.LinkedGoal);

        _taskRepoMock.Verify(repo => repo.UpdateAsync(task), Times.Once);
    }

    [Fact]
    public async Task UpdateTaskAsync_UnlinkFromGoal_UnlinksSuccessfully()
    {
        var taskId = Guid.NewGuid();
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5), goal: goal);
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(task, taskId);

        var request = new UpdateTaskRequest
        {
            GoalId = Guid.Empty
        };

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync(task);

        _taskRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<TaskItem>()))
            .Returns(Task.CompletedTask);

        var result = await _taskService.UpdateTaskAsync(taskId, null, null, null, Guid.Empty);

        Assert.NotNull(result);
        Assert.Null(task.LinkedGoalId);
        Assert.Null(task.LinkedGoal);
        Assert.Null(result.LinkedGoalId);

        _taskRepoMock.Verify(repo => repo.UpdateAsync(task), Times.Once);
        _goalRepoMock.Verify(repo => repo.UpdateAsync(It.IsAny<Goal>()), Times.Never);
    }



    [Fact]
    public async Task UpdateTaskStatusAsync_ValidTask_UpdatesStatus()
    {
        var taskId = Guid.NewGuid();
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(task, taskId);

        var newStatus = TrackableEntityStatus.Completed;

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync(task);

        _taskRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<TaskItem>()))
            .Returns(Task.CompletedTask);

        var result = await _taskService.UpdateTaskStatusAsync(taskId, newStatus);

        Assert.True(result);
        Assert.Equal(newStatus, task.Status);

        if (task.LinkedGoal != null)
        {
            _goalRepoMock.Verify(repo => repo.UpdateAsync(task.LinkedGoal), Times.Once);
        }
    }

    [Fact]
    public async Task UpdateTaskStatusAsync_TaskNotFound_ReturnsFalse()
    {
        var taskId = Guid.NewGuid();

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync((TaskItem?)null);

        var result = await _taskService.UpdateTaskStatusAsync(taskId, TrackableEntityStatus.Completed);

        Assert.False(result);
    }

    [Fact]
    public async Task UpdateTaskStatusAsync_WithLinkedGoal_UpdatesGoal()
    {
        var taskId = Guid.NewGuid();
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5), goal: goal);
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(task, taskId);

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync(task);

        _taskRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<TaskItem>()))
            .Returns(Task.CompletedTask);

        _goalRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<Goal>()))
            .Returns(Task.CompletedTask);

        var result = await _taskService.UpdateTaskStatusAsync(taskId, TrackableEntityStatus.Completed);

        Assert.True(result);
        _goalRepoMock.Verify(repo => repo.UpdateAsync(goal), Times.Once);
    }

    [Fact]
    public async Task DeleteTaskAsync_TaskExists_ReturnsTrue()
    {
        var taskId = Guid.NewGuid();
        var task = TaskItem.Create("Task to Delete", DateTime.UtcNow.AddDays(5));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(task, taskId);

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync(task);

        _taskRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<TaskItem>()))
            .Returns(Task.CompletedTask);

        var result = await _taskService.DeleteTaskAsync(taskId);

        Assert.True(result);
        Assert.Equal(TrackableEntityStatus.Deleted, task.Status);

        _taskRepoMock.Verify(repo => repo.GetByIdAsync(taskId), Times.Once);
        _taskRepoMock.Verify(repo => repo.UpdateAsync(task), Times.Once);
    }

    [Fact]
    public async Task DeleteTaskAsync_TaskLinkedToGoal_UpdatesGoalStatus()
    {
        var taskId = Guid.NewGuid();
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5), goal: goal);
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(task, taskId);

        _taskRepoMock
            .Setup(repo => repo.GetByIdAsync(taskId))
            .ReturnsAsync(task);

        _taskRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<TaskItem>()))
            .Returns(Task.CompletedTask);

        _goalRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<Goal>()))
            .Returns(Task.CompletedTask);

        var result = await _taskService.DeleteTaskAsync(taskId);

        Assert.True(result);
        Assert.Equal(TrackableEntityStatus.Deleted, task.Status);
        Assert.DoesNotContain(task, goal.Tasks);

        _taskRepoMock.Verify(repo => repo.GetByIdAsync(taskId), Times.Once);
        _taskRepoMock.Verify(repo => repo.UpdateAsync(task), Times.Once);
        _goalRepoMock.Verify(repo => repo.UpdateAsync(goal), Times.Once);
    }

    [Fact]
    public async Task GetTasksByGoalIdAsync_ValidGoal_ReturnsTasks()
    {
        var goalId = Guid.NewGuid();
        var tasks = new List<TaskItem>
        {
            TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3)),
            TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5))
        };

        _taskRepoMock
            .Setup(repo => repo.GetTasksByGoalIdAsync(goalId))
            .ReturnsAsync(tasks);

        var result = await _taskService.GetTasksByGoalIdAsync(goalId);

        Assert.Equal(2, result.Count());
        Assert.Equal(tasks[0].Title, result.First().Title);
        Assert.Equal(tasks[1].Title, result.Last().Title);
    }

    [Fact]
    public async Task GetTasksByGoalIdAsync_NoTasks_ReturnsEmptyList()
    {
        var goalId = Guid.NewGuid();

        _taskRepoMock
            .Setup(repo => repo.GetTasksByGoalIdAsync(goalId))
            .ReturnsAsync(new List<TaskItem>());

        var result = await _taskService.GetTasksByGoalIdAsync(goalId);

        Assert.Empty(result);
    }

}
