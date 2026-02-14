using GoalTracker.API.Models;
using GoalTracker.API.Services;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;
using Moq;

namespace GoalTracker.Tests.UnitTests.Services;

public class GoalServiceTests
{
    private readonly Mock<IGoalRepository> _goalRepoMock;
    private readonly Mock<ITaskRepository> _taskRepoMock;
    private readonly GoalService _goalService;

    public GoalServiceTests()
    {
        _goalRepoMock = new Mock<IGoalRepository>();
        _taskRepoMock = new Mock<ITaskRepository>();
        _goalService = new GoalService(_goalRepoMock.Object, _taskRepoMock.Object);
    }

    [Fact]
    public async Task GetAllGoalsAsync_ReturnsAllGoals()
    {
        var goals = new List<Goal>
        {
            Goal.Create("Goal 1", DateTime.UtcNow.AddDays(7)),
            Goal.Create("Goal 2", DateTime.UtcNow.AddDays(14))
        };

        _goalRepoMock
            .Setup(repo => repo.GetAllAsync())
            .ReturnsAsync(goals);

        var result = await _goalService.GetAllGoalsAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(goals[0].Title, result[0].Title);
        Assert.Equal(goals[1].Title, result[1].Title);
    }

    [Fact]
    public async Task GetGoalByIdAsync_GoalExists_ReturnsGoalResponse()
    {
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Test Goal", DateTime.UtcNow.AddDays(7), "Description");

        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync(goal);

        var result = await _goalService.GetGoalByIdAsync(goalId);

        Assert.NotNull(result);
        Assert.Equal(goalId, result.Id);
        Assert.Equal(goal.Title, result.Title);
        Assert.Equal(goal.Description, result.Description);
    }

    [Fact]
    public async Task GetGoalByIdAsync_GoalNotFound_ReturnsNull()
    {
        var goalId = Guid.NewGuid();

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync((Goal?)null);

        var result = await _goalService.GetGoalByIdAsync(goalId);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateGoalAsync_ValidRequest_ReturnsGoalResponse()
    {
        var request = new CreateGoalsRequest
        {
            Title = "Title",
            Deadline = DateTime.UtcNow.AddDays(30),
            Description = "Some text"
        };

        Goal? capturedGoal = null;
        _goalRepoMock
            .Setup(repo => repo.AddAsync(It.IsAny<Goal>()))
            .Callback<Goal>(g => capturedGoal = g)
            .ReturnsAsync((Goal g) => g);

        var result = await _goalService.CreateGoalAsync(request);

        Assert.NotNull(result);
        Assert.Equal(request.Title, result.Title);
        Assert.Equal(request.Deadline, result.Deadline);
        Assert.Equal(request.Description, result.Description);
        Assert.Equal(TrackableEntityStatus.NotStarted, result.Status);
        Assert.Equal(0, result.Progress);

        _goalRepoMock.Verify(repo => repo.AddAsync(It.IsAny<Goal>()), Times.Once);
    }

    [Fact]
    public async Task CreateGoalAsync_WithPastDeadline_ThrowsException()
    {
        var request = new CreateGoalsRequest
        {
            Title = "Goal",
            Deadline = DateTime.UtcNow.AddDays(-1)
        };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _goalService.CreateGoalAsync(request));
    }

    [Fact]
    public async Task UpdateGoalAsync_ValidRequest_UpdatesAndReturnsGoal()
    {
        var goalId = Guid.NewGuid();
        var existingGoal = Goal.Create("Old Title", DateTime.UtcNow.AddDays(1), "Old Description");
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(existingGoal, goalId);

        var updateRequest = new UpdateGoalRequest
        {
            Title = "New Title",
            Description = "New Description",
            Deadline = DateTime.UtcNow.AddDays(7)
        };

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync(existingGoal);

        _goalRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<Goal>()))
            .Returns(Task.CompletedTask);

        var result = await _goalService.UpdateGoalAsync(goalId, updateRequest);

        Assert.NotNull(result);
        Assert.Equal(updateRequest.Title, existingGoal.Title);
        Assert.Equal(updateRequest.Description, existingGoal.Description);
        Assert.Equal(updateRequest.Deadline, existingGoal.Deadline);

        _goalRepoMock.Verify(repo => repo.UpdateAsync(existingGoal), Times.Once);
    }

    [Fact]
    public async Task DeleteGoalAsync_GoalExists_ReturnsTrue()
    {
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Test Goal", DateTime.UtcNow.AddDays(7));

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync(goal);

        _goalRepoMock
            .Setup(repo => repo.UpdateAsync(It.IsAny<Goal>()))
            .Returns(Task.CompletedTask);

        var result = await _goalService.DeleteGoalAsync(goalId);

        Assert.True(result);
        _goalRepoMock.Verify(repo => repo.GetByIdAsync(goalId), Times.Once);
        _goalRepoMock.Verify(repo => repo.UpdateAsync(goal), Times.Once);
        _goalRepoMock.Verify(repo => repo.DeleteAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task DeleteGoalAsync_GoalNotFound_ReturnsFalse()
    {
        var goalId = Guid.NewGuid();

        _goalRepoMock
            .Setup(repo => repo.GetByIdAsync(goalId))
            .ReturnsAsync((Goal?)null);

        var result = await _goalService.DeleteGoalAsync(goalId);

        Assert.False(result);

        _goalRepoMock.Verify(repo => repo.GetByIdAsync(goalId), Times.Once);
        _goalRepoMock.Verify(repo => repo.UpdateAsync(It.IsAny<Goal>()), Times.Never);
    }

    [Fact]
    public async Task GetGoalTasksAsync_GoalWithTasks_ReturnsTaskResponses()
    {
        var goalId = Guid.NewGuid();
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(7));
        typeof(TrackableEntity).GetProperty("Id")?.SetValue(goal, goalId);

        var tasks = new List<TaskItem>
        {
            TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3), goal: goal),
            TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5), goal: goal)
        };

        _taskRepoMock
            .Setup(repo => repo.GetTasksByGoalIdAsync(goalId))
            .ReturnsAsync(tasks);

        var result = await _goalService.GetGoalTasksAsync(goalId);

        Assert.Equal(2, result.Count);
        Assert.Equal(tasks[0].Title, result[0].Title);
        Assert.Equal(tasks[1].Title, result[1].Title);
        Assert.All(result, r => Assert.Equal(goalId, r.GoalId));

        _taskRepoMock.Verify(
            repo => repo.GetTasksByGoalIdAsync(goalId),
            Times.Once);
    }

    [Fact]
    public async Task GetGoalTasksAsync_GoalWithNoTasks_ReturnsEmptyList()
    {
        var goalId = Guid.NewGuid();

        _taskRepoMock
            .Setup(repo => repo.GetTasksByGoalIdAsync(goalId))
            .ReturnsAsync(new List<TaskItem>());

        var result = await _goalService.GetGoalTasksAsync(goalId);

        Assert.Empty(result);
    }
}
