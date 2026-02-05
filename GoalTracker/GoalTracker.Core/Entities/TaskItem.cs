namespace GoalTracker.Core.Entities;

public class TaskItem : TrackableEntity
{
    public Goal? LinkedGoal { get; private set; } = null;
    public Guid? LinkedGoalId { get; private set; } = null;

    protected TaskItem() : base() { }

    protected TaskItem(string title, DateTime deadline, string? description = null, Goal? goal = null)
    : base(title, deadline, description)
    {
        LinkedGoal = goal;
    }

    public static TaskItem Create(string title, DateTime deadline, string? description = null, Goal? goal = null)
    {
        return new TaskItem(title, deadline, description, goal);
    }

    public override void UpdateStatusAuto()
    {
        if (Deadline < DateTime.UtcNow &&
            Status != TrackableEntityStatus.Completed &&
            Status != TrackableEntityStatus.Deleted)
        {
            Status = TrackableEntityStatus.Fail;
        }
    }

    public void LinkToGoal(Goal goal)
    {
        if (LinkedGoal != null && LinkedGoal.Id == goal.Id)
        {
            return;
        }

        if (Deadline > goal.Deadline)
        {
            throw new InvalidOperationException("Task deadline can not be later then goal deadline");
        }

        LinkedGoal = goal;
        LinkedGoalId = goal.Id;
    }

    public void UnlinkFromGoal()
    {
        LinkedGoal = null;
        LinkedGoalId = null;
    }

    public override void Delete()
    {
        Status = TrackableEntityStatus.Deleted;
        UnlinkFromGoal();
    }
}

