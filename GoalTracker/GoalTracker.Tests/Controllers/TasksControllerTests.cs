using GoalTracker.API.Controllers;
using GoalTracker.API.Models;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using Moq;

namespace GoalTracker.Tests.Controllers;

public class TasksControllerTests
{
    private readonly Mock<ITaskService> _mockTaskService;
    private readonly TasksController _controller;

    public TasksControllerTests()
    {
        _mockTaskService = new Mock<ITaskService>();
        _controller = new TasksController(_mockTaskService.Object);
    }

    [Fact]
    public async Task GetTasks_ReturnsOkResult_WithListOfTasks()
    {
        var tasks = new List<TaskItem>
        {
            CreateTestTask("Task 1", TrackableEntityStatus.NotStarted),
            CreateTestTask("Task 2", TrackableEntityStatus.InProgress)
        };

        _mockTaskService.Setup(service => service.GetAllTasksAsync())
            .ReturnsAsync(tasks);

        var result = await _controller.GetTasks();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedTasks = Assert.IsType<List<TaskResponse>>(okResult.Value);
        Assert.Equal(2, returnedTasks.Count);
        Assert.Equal("Task 1", returnedTasks[0].Title);
        Assert.Equal("Task 2", returnedTasks[1].Title);
    }

    [Fact]
    public async Task GetTasks_ReturnsEmptyList_WhenNoTasks()
    {
        _mockTaskService.Setup(service => service.GetAllTasksAsync())
            .ReturnsAsync(new List<TaskItem>());

        var result = await _controller.GetTasks();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedTasks = Assert.IsType<List<TaskResponse>>(okResult.Value);
        Assert.Empty(returnedTasks);
    }

    [Fact]
    public async Task GetTask_WithInvalidId_ReturnsNotFound()
    {
        var taskId = Guid.NewGuid();
        _mockTaskService.Setup(service => service.GetTaskByIdAsync(taskId))
            .ReturnsAsync((TaskItem?)null);

        var result = await _controller.GetTask(taskId);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task CreateTask_WithValidRequest_ReturnsCreatedAtAction()
    {
        var deadline = DateTime.UtcNow.AddDays(3);
        var goalId = Guid.NewGuid();
        var request = new CreateTaskRequest
        {
            Title = "New Task",
            Description = "Task Description",
            Deadline = deadline,
            GoalId = goalId
        };

        var createdTask = CreateTestTask(request.Title, TrackableEntityStatus.NotStarted);
        var taskId = Guid.NewGuid();
        typeof(TrackableEntity).GetProperty(nameof(TaskItem.Id))?
            .SetValue(createdTask, taskId);

        _mockTaskService.Setup(service => service.CreateTaskAsync(
                request.Title,
                request.Deadline,
                request.Description,
                request.GoalId))
            .ReturnsAsync(createdTask);

        var result = await _controller.CreateTask(request);

        var createdAtActionResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(TasksController.GetTask), createdAtActionResult.ActionName);
        Assert.Equal(taskId, createdAtActionResult.RouteValues?["id"]);

        var returnedTask = Assert.IsType<TaskResponse>(createdAtActionResult.Value);
        Assert.Equal(taskId, returnedTask.Id);
        Assert.Equal(request.Title, returnedTask.Title);
    }

    [Fact]
    public async Task CreateTask_WithoutGoalId_ReturnsCreatedAtAction()
    {
        var request = new CreateTaskRequest
        {
            Title = "Independent Task",
            Deadline = DateTime.UtcNow.AddDays(3),
            GoalId = null
        };

        var createdTask = CreateTestTask(request.Title, TrackableEntityStatus.NotStarted);
        _mockTaskService.Setup(service => service.CreateTaskAsync(
                request.Title,
                request.Deadline,
                request.Description,
                null))
            .ReturnsAsync(createdTask);

        var result = await _controller.CreateTask(request);

        var createdAtActionResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var returnedTask = Assert.IsType<TaskResponse>(createdAtActionResult.Value);
        Assert.Null(returnedTask.GoalId);
    }

    [Fact]
    public async Task CreateTask_WithInvalidModelState_ReturnsBadRequest()
    {
        _controller.ModelState.AddModelError("Title", "Title is required");
        var request = new CreateTaskRequest();

        var result = await _controller.CreateTask(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task UpdateTask_WithValidIdAndRequest_ReturnsNoContent()
    {
        var taskId = Guid.NewGuid();
        var request = new UpdateTaskRequest
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Deadline = DateTime.UtcNow.AddDays(5)
        };

        var updatedTask = CreateTestTask(request.Title, TrackableEntityStatus.InProgress);
        _mockTaskService.Setup(service => service.UpdateTaskAsync(
                taskId,
                request.Title,
                request.Description,
                request.Deadline,
                request.GoalId))
            .ReturnsAsync(updatedTask);

        var result = await _controller.UpdateTask(taskId, request);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateTask_WithInvalidId_ReturnsNotFound()
    {
        var taskId = Guid.NewGuid();
        var request = new UpdateTaskRequest { Title = "Updated Title" };

        _mockTaskService.Setup(service => service.UpdateTaskAsync(
                taskId,
                request.Title,
                request.Description,
                request.Deadline,
                request.GoalId))
            .ReturnsAsync((TaskItem?)null);

        var result = await _controller.UpdateTask(taskId, request);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdateTaskStatus_WithValidId_ReturnsNoContent()
    {
        var taskId = Guid.NewGuid();
        var request = new UpdateTaskStatusRequest
        {
            Status = TrackableEntityStatus.InProgress
        };

        _mockTaskService.Setup(service => service.UpdateTaskStatusAsync(taskId, request.Status))
            .ReturnsAsync(true);

        var result = await _controller.UpdateTaskStatus(taskId, request);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateTaskStatus_WithInvalidId_ReturnsNotFound()
    {
        var taskId = Guid.NewGuid();
        var request = new UpdateTaskStatusRequest
        {
            Status = TrackableEntityStatus.Completed
        };

        _mockTaskService.Setup(service => service.UpdateTaskStatusAsync(taskId, request.Status))
            .ReturnsAsync(false);

        var result = await _controller.UpdateTaskStatus(taskId, request);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DeleteTask_WithValidId_ReturnsNoContent()
    {
        var taskId = Guid.NewGuid();
        _mockTaskService.Setup(service => service.DeleteTaskAsync(taskId))
            .ReturnsAsync(true);

        var result = await _controller.DeleteTask(taskId);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task DeleteTask_WithInvalidId_ReturnsNotFound()
    {
        var taskId = Guid.NewGuid();
        _mockTaskService.Setup(service => service.DeleteTaskAsync(taskId))
            .ReturnsAsync(false);

        var result = await _controller.DeleteTask(taskId);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetTasksByGoal_WithValidGoalId_ReturnsOkResultWithTasks()
    {
        var goalId = Guid.NewGuid();
        var tasks = new List<TaskItem>
        {
            CreateTestTask("Task 1", TrackableEntityStatus.NotStarted),
            CreateTestTask("Task 2", TrackableEntityStatus.InProgress)
        };

        _mockTaskService.Setup(service => service.GetTasksByGoalIdAsync(goalId))
            .ReturnsAsync(tasks);

        var result = await _controller.GetTasksByGoal(goalId);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedTasks = Assert.IsType<List<TaskResponse>>(okResult.Value);
        Assert.Equal(2, returnedTasks.Count);
    }

    [Fact]
    public async Task GetTasksByGoal_WithValidGoalIdButNoTasks_ReturnsEmptyList()
    {
        var goalId = Guid.NewGuid();
        _mockTaskService.Setup(service => service.GetTasksByGoalIdAsync(goalId))
            .ReturnsAsync(new List<TaskItem>());

        var result = await _controller.GetTasksByGoal(goalId);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedTasks = Assert.IsType<List<TaskResponse>>(okResult.Value);
        Assert.Empty(returnedTasks);
    }

    private TaskItem CreateTestTask(string title, TrackableEntityStatus status, Guid? goalId = null)
    {
        Goal? goal = null;
        if (goalId.HasValue)
        {
            goal = Goal.Create("Test Goal", DateTime.UtcNow.AddDays(7));
            typeof(TrackableEntity).GetProperty(nameof(Goal.Id))?
                .SetValue(goal, goalId.Value);
        }

        var task = TaskItem.Create(title, DateTime.UtcNow.AddDays(3), null, goal);

        typeof(TrackableEntity).GetProperty(nameof(TaskItem.Status))?
            .SetValue(task, status);

        return task;
    }
}