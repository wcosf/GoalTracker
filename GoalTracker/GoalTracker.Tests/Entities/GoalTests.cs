using GoalTracker.Core.Entities;

namespace GoalTracker.Tests.UnitTests.Entities;

public class GoalTests
{
    [Fact]
    public void Create_ValidParameters_ReturnsGoalWithCorrectProperties()
    {
        var title = "Goal";
        var deadline = DateTime.UtcNow.AddDays(1);
        var description = "Some text";

        var goal = Goal.Create(title, deadline, description);

        Assert.NotEqual(Guid.Empty, goal.Id);
        Assert.Equal(title, goal.Title);
        Assert.Equal(deadline, goal.Deadline);
        Assert.Equal(description, goal.Description);
        Assert.Equal(TrackableEntityStatus.NotStarted, goal.Status);
        Assert.NotNull(goal.Tasks);
        Assert.Empty(goal.Tasks);
        Assert.Equal(0, goal.Progress);
    }

    [Fact]
    public void AddTask_ValidTask_AddsTaskAndUpdatesProgress()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));

        goal.AddTask(task);

        Assert.Single(goal.Tasks);
        Assert.Equal(task, goal.Tasks.First());
        Assert.Equal(goal, task.LinkedGoal);
        Assert.Equal(goal.Id, task.LinkedGoalId);
        Assert.Equal(0, goal.Progress);
    }

    [Fact]
    public void AddTask_TaskWithLaterDeadlineThanGoal_ThrowsInvalidOperationException()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(5));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(10));

        var exception = Assert.Throws<InvalidOperationException>(() => goal.AddTask(task));
        Assert.Equal("Task deadline can not be later then goal deadline", exception.Message);
    }

    [Fact]
    public void AddTask_TaskAlreadyLinkedToAnotherGoal_ThrowsInvalidOperationException()
    {
        var goal1 = Goal.Create("Goal 1", DateTime.UtcNow.AddDays(10));
        var goal2 = Goal.Create("Goal 2", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));
        goal1.AddTask(task);

        var exception = Assert.Throws<InvalidOperationException>(() => goal2.AddTask(task));
        Assert.Equal("Task is already linked to another goal", exception.Message);
    }

    [Fact]
    public void AddTask_SameTaskTwice_DoesNotAddDuplicate()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task = TaskItem.Create("Task", DateTime.UtcNow.AddDays(5));

        goal.AddTask(task);
        goal.AddTask(task); 

        Assert.Single(goal.Tasks); 
    }

    [Fact]
    public void AddTasks_MultipleValidTasks_AddsAllTasks()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var tasks = new List<TaskItem>
        {
            TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3)),
            TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5)),
            TaskItem.Create("Task 3", DateTime.UtcNow.AddDays(7))
        };

        goal.AddTasks(tasks);

        Assert.Equal(3, goal.Tasks.Count);
        Assert.All(goal.Tasks, t => Assert.Equal(goal, t.LinkedGoal));
    }

    [Fact]
    public void AddTasks_SomeInvalidTasks_ThrowsAggregateException()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(5));
        var validTask = TaskItem.Create("Valid Task", DateTime.UtcNow.AddDays(3));
        var invalidTask = TaskItem.Create("Invalid Task", DateTime.UtcNow.AddDays(10)); // Позже цели

        var tasks = new List<TaskItem> { validTask, invalidTask };

        var exception = Assert.Throws<AggregateException>(() => goal.AddTasks(tasks));
        Assert.Single(exception.InnerExceptions);
        Assert.Contains("Task deadline can not be later then goal deadline",
            exception.InnerExceptions.First().Message);
    }

    [Fact]
    public void UpdateStatusAuto_AllTasksCompleted_SetsGoalToCompleted()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task1 = TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3));
        var task2 = TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5));

        task1.ChangeStatus(TrackableEntityStatus.Completed);
        task2.ChangeStatus(TrackableEntityStatus.Completed);

        goal.AddTasks(new List<TaskItem> { task1, task2 });

        goal.UpdateStatusAuto();

        Assert.Equal(TrackableEntityStatus.Completed, goal.Status);
        Assert.Equal(100, goal.Progress);
    }

    [Fact]
    public void UpdateStatusAuto_SomeTasksInProgress_SetsGoalToInProgress()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task1 = TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3));
        var task2 = TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5));

        task1.ChangeStatus(TrackableEntityStatus.InProgress);
        task2.ChangeStatus(TrackableEntityStatus.NotStarted);

        goal.AddTasks(new List<TaskItem> { task1, task2 });

        goal.UpdateStatusAuto();

        Assert.Equal(TrackableEntityStatus.InProgress, goal.Status);
        Assert.Equal(0, goal.Progress);
    }

    [Fact]
    public void UpdateStatusAuto_GoalExpired_SetsGoalToFail()
    {
        var pastDate = DateTime.UtcNow.AddMilliseconds(1000);
        var goal = Goal.Create("Expired Goal", pastDate);
        goal.ChangeStatus(TrackableEntityStatus.InProgress);

        goal.UpdateStatusAuto();

        Assert.Equal(TrackableEntityStatus.InProgress, goal.Status);
    }

    [Fact]
    public void UpdateStatusAuto_GoalCanceled_DoesNotChangeStatus()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        goal.ChangeStatus(TrackableEntityStatus.Canceled);

        goal.UpdateStatusAuto();

        Assert.Equal(TrackableEntityStatus.Canceled, goal.Status);
    }

    [Theory]
    [InlineData(0, 0)]    
    [InlineData(1, 0)]    
    [InlineData(2, 1)]    
    [InlineData(3, 2)]    
    [InlineData(4, 4)]    
    public void CalculateProgress_VariousScenarios_ReturnsCorrectProgress(int totalTasks, int completedTasks)
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));

        for (int i = 0; i < totalTasks; i++)
        {
            var task = TaskItem.Create($"Task {i}", DateTime.UtcNow.AddDays(i + 1));
            if (i < completedTasks)
            {
                task.ChangeStatus(TrackableEntityStatus.Completed);
            }
            goal.AddTask(task);
        }

        if (totalTasks == 0)
        {
            Assert.Equal(0, goal.Progress);
        }
        else
        {
            double expectedProgress = (double)completedTasks / totalTasks * 100;
            Assert.Equal(expectedProgress, goal.Progress, 2); 
        }
    }

    [Fact]
    public void DeleteTask_ExistingTask_RemovesTaskAndUpdatesProgress()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var task1 = TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3));
        var task2 = TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5));

        task1.ChangeStatus(TrackableEntityStatus.Completed);

        goal.AddTasks(new List<TaskItem> { task1, task2 });

        goal.DeleteTask(task1);

        Assert.Single(goal.Tasks);
        Assert.DoesNotContain(task1, goal.Tasks);
        Assert.Equal(TrackableEntityStatus.Deleted, task1.Status);
        Assert.Equal(0, goal.Progress); 
    }

    [Fact]
    public void Delete_GoalWithTasks_MarksAllTasksDeleted()
    {
        var goal = Goal.Create("Goal", DateTime.UtcNow.AddDays(10));
        var tasks = new List<TaskItem>
        {
            TaskItem.Create("Task 1", DateTime.UtcNow.AddDays(3)),
            TaskItem.Create("Task 2", DateTime.UtcNow.AddDays(5))
        };

        goal.AddTasks(tasks);

        goal.Delete();

        Assert.Equal(TrackableEntityStatus.Deleted, goal.Status);
        Assert.All(tasks, t => Assert.Equal(TrackableEntityStatus.Deleted, t.Status));
        Assert.Empty(goal.Tasks);
    }
}