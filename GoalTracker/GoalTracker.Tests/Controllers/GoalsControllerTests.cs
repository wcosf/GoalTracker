using Microsoft.AspNetCore.Mvc;
using Moq;
using GoalTracker.API.Controllers;
using GoalTracker.API.Models;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;
using Xunit;

namespace GoalTracker.Tests.Controllers;

public class GoalsControllerTests
{
    private readonly Mock<IGoalService> _mockGoalService;
    private readonly GoalsController _controller;

    public GoalsControllerTests()
    {
        _mockGoalService = new Mock<IGoalService>();
        _controller = new GoalsController(_mockGoalService.Object);
    }

    [Fact]
    public async Task GetGoals_ReturnsOkResult_WithListOfGoals()
    {
        var goals = new List<Goal>
        {
            CreateTestGoal("Goal 1", 50),
            CreateTestGoal("Goal 2", 75)
        };

        _mockGoalService.Setup(service => service.GetAllGoalsAsync())
            .ReturnsAsync(goals);

        var result = await _controller.GetGoals();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedGoals = Assert.IsType<List<GoalResponse>>(okResult.Value);
        Assert.Equal(2, returnedGoals.Count);
        Assert.Equal("Goal 1", returnedGoals[0].Title);
        Assert.Equal(50, returnedGoals[0].Progress);
        Assert.Equal("Goal 2", returnedGoals[1].Title);
        Assert.Equal(75, returnedGoals[1].Progress);
    }

    [Fact]
    public async Task GetGoals_ReturnsOkResult_WithEmptyList_WhenNoGoals()
    {
        _mockGoalService.Setup(service => service.GetAllGoalsAsync())
            .ReturnsAsync(new List<Goal>());

        var result = await _controller.GetGoals();

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedGoals = Assert.IsType<List<GoalResponse>>(okResult.Value);
        Assert.Empty(returnedGoals);
    }

    [Fact]
    public async Task GetGoal_WithValidId_ReturnsOkResultWithCorrectId()
    {
        var goalId = Guid.NewGuid();
        var goal = CreateTestGoal("Test Goal", 30);

        typeof(TrackableEntity).GetProperty(nameof(Goal.Id))?
            .SetValue(goal, goalId);

        _mockGoalService.Setup(service => service.GetGoalByIdAsync(goalId))
            .ReturnsAsync(goal);

        var result = await _controller.GetGoal(goalId);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedGoal = Assert.IsType<GoalResponse>(okResult.Value);
        Assert.Equal(goalId, returnedGoal.Id);
        Assert.Equal("Test Goal", returnedGoal.Title);
        Assert.Equal(30, returnedGoal.Progress);

        _mockGoalService.Verify(service => service.GetGoalByIdAsync(goalId), Times.Once);
    }

    [Fact]
    public async Task GetGoal_WithInvalidId_ReturnsNotFound()
    {
        var goalId = Guid.NewGuid();
        _mockGoalService.Setup(service => service.GetGoalByIdAsync(goalId))
            .ReturnsAsync((Goal?)null);

        var result = await _controller.GetGoal(goalId);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task CreateGoal_WithValidRequest_ReturnsCreatedAtAction()
    {
        var deadline = DateTime.UtcNow.AddDays(7);
        var request = new CreateGoalsRequest
        {
            Title = "New Goal",
            Description = "Description",
            Deadline = deadline
        };

        var createdGoal = CreateTestGoal(request.Title, 0, request.Description);
        var goalId = Guid.NewGuid();
        typeof(TrackableEntity).GetProperty(nameof(Goal.Id))?
            .SetValue(createdGoal, goalId);

        _mockGoalService.Setup(service => service.CreateGoalAsync(
                request.Title,
                request.Deadline,
                request.Description))
            .ReturnsAsync(createdGoal);

        var result = await _controller.CreateGoal(request);

        var createdAtActionResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(GoalsController.GetGoal), createdAtActionResult.ActionName);
        Assert.Equal(goalId, createdAtActionResult.RouteValues?["id"]);

        var returnedGoal = Assert.IsType<GoalResponse>(createdAtActionResult.Value);
        Assert.Equal(goalId, returnedGoal.Id);
        Assert.Equal(request.Title, returnedGoal.Title);
        Assert.Equal(request.Description, returnedGoal.Description);
        Assert.Equal(0, returnedGoal.Progress);
        Assert.Equal(TrackableEntityStatus.NotStarted, returnedGoal.Status);
    }

    [Fact]
    public async Task CreateGoal_WithInvalidModelState_ReturnsBadRequest()
    {
        _controller.ModelState.AddModelError("Title", "Title is required");
        var request = new CreateGoalsRequest();

        var result = await _controller.CreateGoal(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateGoal_WhenServiceThrowsException_ReturnsBadRequest()
    {
        var request = new CreateGoalsRequest
        {
            Title = "New Goal",
            Deadline = DateTime.UtcNow.AddDays(-1)
        };

        _mockGoalService.Setup(service => service.CreateGoalAsync(
                request.Title,
                request.Deadline,
                request.Description))
            .ThrowsAsync(new ArgumentException("Deadline cannot be in the past"));

        var result = await _controller.CreateGoal(request);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Deadline cannot be in the past", badRequestResult.Value);
    }

    [Fact]
    public async Task UpdateGoal_WithValidIdAndRequest_ReturnsNoContent()
    {
        var goalId = Guid.NewGuid();
        var request = new UpdateGoalRequest
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Deadline = DateTime.UtcNow.AddDays(14)
        };

        var updatedGoal = CreateTestGoal(request.Title, 50, request.Description);
        _mockGoalService.Setup(service => service.UpdateGoalAsync(
                goalId,
                request.Title,
                request.Description,
                request.Deadline))
            .ReturnsAsync(updatedGoal);

        var result = await _controller.UpdateGoal(goalId, request);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateGoal_WithInvalidId_ReturnsNotFound()
    {
        var goalId = Guid.NewGuid();
        var request = new UpdateGoalRequest { Title = "Updated Title" };

        _mockGoalService.Setup(service => service.UpdateGoalAsync(
                goalId,
                request.Title,
                request.Description,
                request.Deadline))
            .ReturnsAsync((Goal?)null);

        var result = await _controller.UpdateGoal(goalId, request);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdateGoal_WithInvalidModelState_ReturnsBadRequest()
    {
        var goalId = Guid.NewGuid();
        var request = new UpdateGoalRequest();
        _controller.ModelState.AddModelError("Title", "Title cannot be empty");

        var result = await _controller.UpdateGoal(goalId, request);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task DeleteGoal_WithValidId_ReturnsNoContent()
    {
        var goalId = Guid.NewGuid();
        _mockGoalService.Setup(service => service.DeleteGoalAsync(goalId))
            .ReturnsAsync(true);

        var result = await _controller.DeleteGoal(goalId);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task DeleteGoal_WithInvalidId_ReturnsNotFound()
    {
        var goalId = Guid.NewGuid();
        _mockGoalService.Setup(service => service.DeleteGoalAsync(goalId))
            .ReturnsAsync(false);

        var result = await _controller.DeleteGoal(goalId);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetGoalTasks_WithValidGoalId_ReturnsOkResultWithTasks()
    {
        var goalId = Guid.NewGuid();
        var goal = CreateTestGoal("Test Goal", 0);
        typeof(TrackableEntity).GetProperty(nameof(Goal.Id))?
            .SetValue(goal, goalId);

        var tasks = new List<TaskItem>
        {
            CreateTestTask("Task 1", TrackableEntityStatus.NotStarted, goal),
            CreateTestTask("Task 2", TrackableEntityStatus.InProgress, goal)
        };

        _mockGoalService.Setup(service => service.GetGoalByIdAsync(goalId))
            .ReturnsAsync(goal);
        _mockGoalService.Setup(service => service.GetGoalTasksAsync(goalId))
            .ReturnsAsync(tasks);

        var result = await _controller.GetGoalTasks(goalId);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedTasks = Assert.IsType<List<TaskResponse>>(okResult.Value);
        Assert.Equal(2, returnedTasks.Count);
        Assert.Equal("Task 1", returnedTasks[0].Title);
        Assert.Equal("Task 2", returnedTasks[1].Title);
        Assert.All(returnedTasks, task => Assert.Equal(goalId, task.GoalId));
    }

    [Fact]
    public async Task GetGoalTasks_WithInvalidGoalId_ReturnsNotFound()
    {
        var goalId = Guid.NewGuid();
        _mockGoalService.Setup(service => service.GetGoalByIdAsync(goalId))
            .ReturnsAsync((Goal?)null);

        var result = await _controller.GetGoalTasks(goalId);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetGoalTasks_WithValidGoalIdButNoTasks_ReturnsEmptyList()
    {
        var goalId = Guid.NewGuid();
        var goal = CreateTestGoal("Test Goal", 0);
        typeof(TrackableEntity).GetProperty(nameof(Goal.Id))?
            .SetValue(goal, goalId);

        _mockGoalService.Setup(service => service.GetGoalByIdAsync(goalId))
            .ReturnsAsync(goal);
        _mockGoalService.Setup(service => service.GetGoalTasksAsync(goalId))
            .ReturnsAsync(new List<TaskItem>());

        var result = await _controller.GetGoalTasks(goalId);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedTasks = Assert.IsType<List<TaskResponse>>(okResult.Value);
        Assert.Empty(returnedTasks);
    }

    private Goal CreateTestGoal(string title, int progress, string? description = null)
    {
        var goal = Goal.Create(title, DateTime.UtcNow.AddDays(7), description);

        if (progress > 0)
        {
            typeof(Goal).GetProperty(nameof(Goal.Progress))?
                .SetValue(goal, progress);
        }

        return goal;
    }

    private TaskItem CreateTestTask(string title, TrackableEntityStatus status, Goal? goal = null)
    {
        var task = TaskItem.Create(title, DateTime.UtcNow.AddDays(3), null, goal);

        typeof(TrackableEntity).GetProperty(nameof(TaskItem.Status))?
            .SetValue(task, status);

        return task;
    }

}