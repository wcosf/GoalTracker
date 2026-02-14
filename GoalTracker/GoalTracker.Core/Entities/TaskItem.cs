namespace GoalTracker.Core.Entities;

public class TaskItem : TrackableEntity
{
    public Goal? LinkedGoal { get; private set; } = null;
    public Guid? LinkedGoalId { get; private set; } = null;

    protected TaskItem() : base() { }

    protected TaskItem(string title, DateTime deadline, string? description = null, Goal? goal = null)
    : base(title, deadline, description)
    {
        if (goal != null)
        {
            LinkToGoal(goal);
        }
    }

    public static TaskItem Create(string title, DateTime deadline, string? description = null, Goal? goal = null)
    {
        return new TaskItem(title, deadline, description, goal);
    }

    public override void UpdateStatusAuto()
    {
        if (Status == TrackableEntityStatus.Completed ||
            Status == TrackableEntityStatus.Deleted)
        {
            return;
        }

        if (Deadline < DateTime.UtcNow)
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

        if (LinkedGoal != null)
        {
            LinkedGoal.Tasks.Remove(this);
        }

        LinkedGoal = goal;
        LinkedGoalId = goal.Id;
        if (!goal.Tasks.Contains(this))
        {
            goal.Tasks.Add(this);
        }
    }

    public void UnlinkFromGoal()
    {
        if (LinkedGoal != null)
        {
            LinkedGoal.Tasks.Remove(this);

            LinkedGoal = null;
            LinkedGoalId = null;
        }
    }

    public override void Delete()
    {
        Status = TrackableEntityStatus.Deleted;
        UnlinkFromGoal();
    }
}

