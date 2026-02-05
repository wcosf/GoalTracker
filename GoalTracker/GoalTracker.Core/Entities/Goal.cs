namespace GoalTracker.Core.Entities;

public class Goal : TrackableEntity
{
    public List<TaskItem> Tasks { get; private set; } = new List<TaskItem>();
    private double _progress = 0.0;
    public double Progress
    {
        get => _progress;
        private set
        {
            if (value < 0.0 || value > 100)
            {
                throw new ArgumentException("Progress must be in range [0, 100]", nameof(value));
            }
            _progress = value;

        }

    }
    private const double FullProgressThreshold = 100.0;
    private const double ZeroProgressThreshold = 0.0;
    private const double Epsilon = 1e-10;

    protected Goal() : base() { }

    protected Goal(string title, DateTime deadline, string? description = null)
        : base(title, deadline, description) { }

    public static Goal Create(string title, DateTime deadline, string? description = null)
    {
        return new Goal(title, deadline, description);
    }

    public void AddTask(TaskItem task)
    {
        if (task == null)
        {
            throw new ArgumentNullException(nameof(task));
        }
        if (Tasks.Any(t => t.Id == task.Id))
        {
            return;
        }

        if (task.Deadline > Deadline)
        {
            throw new InvalidOperationException("Task deadline can not be later then goal deadline");
        }
        if (task.LinkedGoal != null && task.LinkedGoal.Id != Id)
        {
            throw new InvalidOperationException("Task is already linked to another goal");
        }
        task.LinkToGoal(this);
        Tasks.Add(task);
        Progress = CalculateProgress();
        UpdateStatusAuto();

    }

    public void AddTasks(List<TaskItem> tasks)
    {
        List<Exception> exceptions = new List<Exception>();
        foreach (TaskItem task in tasks)
        {
            try
            {
                AddTask(task);
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
            }


        }
        if (exceptions.Any())
        {
            throw new AggregateException("Some tasks could not be added", exceptions);
        }

    }

    public override void UpdateStatusAuto()
    {
        if (Status == TrackableEntityStatus.Canceled || Status == TrackableEntityStatus.Deleted)
        {
            return;
        }
        else if (Deadline < DateTime.UtcNow)
        {
            Status = TrackableEntityStatus.Fail;
        }
        else if (Math.Abs(FullProgressThreshold - Progress) < Epsilon)
        {
            Status = TrackableEntityStatus.Completed;
        }
        else if (Progress < Epsilon)
        {
            Status = TrackableEntityStatus.NotStarted;
        }
        else
        {
            Status = TrackableEntityStatus.InProgress;
        }
        foreach (var task in Tasks.Where(t => t.Deadline < DateTime.UtcNow))
        {
            task.UpdateStatusAuto();
        }
    }

    private double CalculateProgress()
    {

        if (!Tasks.Any())
        {
            return 0;
        }

        int completed = Tasks.Count(x => x.Status == TrackableEntityStatus.Completed);


        return (double)completed / Tasks.Count * FullProgressThreshold;
    }

    public void DeleteTask(TaskItem task)
    {
        if (Tasks.Remove(task))
        {
            Progress = CalculateProgress();
            task.Delete();
        }
    }

    public override void Delete()
    {
        foreach (TaskItem t in Tasks)
        {
            t.Delete();
        }
        Tasks.Clear();
        Status = TrackableEntityStatus.Deleted;
    }

}






