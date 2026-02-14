using GoalTracker.Core.Entities;
using Xunit;

namespace GoalTracker.Tests.UnitTests.Entities;

public class TaskItemTests
{
    [Fact]
    public void Create_WithoutGoal_ReturnsIndependentTask()
    {
        var title = "Independent Task";
        var deadline = DateTime.UtcNow.AddDays(7);
        var description = "Task without goal";

        var task = TaskItem.Create(title, deadline, description);

        Assert.Equal(title, task.Title);
        Assert.Equal(deadline, task.Deadline);
        Assert.Equal(description, task.Description);
        Assert.Null(task.LinkedGoal);
        Assert.Null(task.LinkedGoalId);
        Assert.Equal(TrackableEntityStatus.NotStarted, task.Status);
    }

    [Fact]
    public void Create_WithGoal_ReturnsLinkedTask()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5), goal: goal);
        

        Assert.Equal(goal, task.LinkedGoal);
        Assert.Equal(goal.Id, task.LinkedGoalId);
        Assert.Contains(task, goal.Tasks);
    }

    [Fact]
    public void LinkToGoal_ValidGoal_LinksTaskAndGoal()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));

        task.LinkToGoal(goal);

        Assert.Equal(goal, task.LinkedGoal);
        Assert.Equal(goal.Id, task.LinkedGoalId);
        Assert.Contains(task, goal.Tasks);
    }

    [Fact]
    public void LinkToGoal_TaskDeadlineAfterGoal_ThrowsInvalidOperationException()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(5));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(10)); // Позже цели

        var exception = Assert.Throws<InvalidOperationException>(() => task.LinkToGoal(goal));
        Assert.Equal("Task deadline can not be later then goal deadline", exception.Message);
    }

    [Fact]
    public void LinkToGoal_AlreadyLinkedToSameGoal_DoesNothing()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));
        task.LinkToGoal(goal);

        var initialGoalTasksCount = goal.Tasks.Count;

        task.LinkToGoal(goal); 

        Assert.Equal(initialGoalTasksCount, goal.Tasks.Count); 
        Assert.Equal(goal, task.LinkedGoal);
    }

    [Fact]
    public void UnlinkFromGoal_TaskLinked_UnlinksSuccessfully()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));
        task.LinkToGoal(goal);

        task.UnlinkFromGoal();

        Assert.Null(task.LinkedGoal);
        Assert.Null(task.LinkedGoalId);
        Assert.DoesNotContain(task, goal.Tasks);
    }

    [Fact]
    public void UpdateStatusAuto_TaskExpiredButCompleted_DoesNotChangeStatus()
    {
        var pastDate = DateTime.UtcNow.AddMilliseconds(1000);
        var task = TaskItem.Create("Completed Task", pastDate);
        task.ChangeStatus(TrackableEntityStatus.Completed);

        task.UpdateStatusAuto();

        Assert.Equal(TrackableEntityStatus.Completed, task.Status);
    }

    [Fact]
    public void UpdateStatusAuto_TaskDeleted_DoesNotChangeStatus()
    {
        var task = TaskItem.Create("Deleted Task", DateTime.UtcNow.AddDays(5));
        task.ChangeStatus(TrackableEntityStatus.Deleted);

        task.UpdateStatusAuto();

        Assert.Equal(TrackableEntityStatus.Deleted, task.Status);
    }

    [Fact]
    public void Delete_TaskLinkedToGoal_UnlinksAndMarksDeleted()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));
        task.LinkToGoal(goal);

        task.Delete();

        Assert.Equal(TrackableEntityStatus.Deleted, task.Status);
        Assert.Null(task.LinkedGoal);
        Assert.Null(task.LinkedGoalId);
        Assert.DoesNotContain(task, goal.Tasks);
    }

    [Fact]
    public void Delete_IndependentTask_MarksDeleted()
    {
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));

        task.Delete();

        Assert.Equal(TrackableEntityStatus.Deleted, task.Status);
    }
}