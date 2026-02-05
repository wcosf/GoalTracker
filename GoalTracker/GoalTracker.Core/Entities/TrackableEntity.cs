
namespace GoalTracker.Core.Entities;

public abstract class TrackableEntity
{
    public Guid Id { get; protected set; }
    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Title can not be empty", nameof(value));
            }
            if (value.Length > 200)
            {
                throw new ArgumentException("Title can not bigger then 200 characters", nameof(value));
            }
            _title = value;
        }
    }
    public string? Description { get; set; } = null;
    public TrackableEntityStatus Status { get; set; } = TrackableEntityStatus.NotStarted;
    private DateTime _deadline;
    public DateTime Deadline
    {
        get => _deadline;
        set
        {
            if (value <= DateTime.UtcNow)
            {
                throw new ArgumentException("Deadline must be in future", nameof(value));
            }
            _deadline = value;
        }
    }


    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public abstract void Delete();
    public abstract void UpdateStatusAuto();

    protected TrackableEntity()
    {
        Id = Guid.NewGuid();
        _title = "Default Title";
        _deadline = DateTime.UtcNow.AddDays(1);
    }

    public TrackableEntity(string title, DateTime deadline, string? description = null)
    {
        if (Id == Guid.Empty)
        {
            Id = Guid.NewGuid();
        }

        Title = title;
        Deadline = deadline;
        Description = description;
    }

    public void UpdateTitle(string newTitle)
    {
        if (string.IsNullOrWhiteSpace(newTitle))
        {
            throw new ArgumentException("Title can not be empty", nameof(newTitle));
        }
        Title = newTitle;
    }

    public void UpdateDescription(string? newDescription)
    {
        Description = newDescription;
    }

    public void UpdateDeadline(DateTime newDeadline)
    {
        if (newDeadline <= DateTime.UtcNow)
        {
            throw new ArgumentException("Deadline must be in future", nameof(newDeadline));
        }
        Deadline = newDeadline;
    }

    public void ChangeStatus(TrackableEntityStatus status) =>
        Status = status;
}

public enum TrackableEntityStatus
{
    NotStarted, InProgress, Completed, Canceled, Fail, Deleted
}
