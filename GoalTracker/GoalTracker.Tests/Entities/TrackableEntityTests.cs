using GoalTracker.Core.Entities;
using Xunit;

namespace GoalTracker.Tests.UnitTests.Entities;

public class TrackableEntityTests
{
    private class TestTrackableEntity : TrackableEntity
    {
        public TestTrackableEntity() : base() { }

        public TestTrackableEntity(string title, DateTime deadline, string? description = null)
            : base(title, deadline, description) { }

        public override void Delete()
        {
            Status = TrackableEntityStatus.Deleted;
        }

        public override void UpdateStatusAuto()
        {
            if (Deadline < DateTime.UtcNow)
            {
                Status = TrackableEntityStatus.Fail;
            }
        }


    }
    [Fact]
    public void Constructor_Default_InitializesPropertiesCorrectly()
    {
        var entity = new TestTrackableEntity();

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal("Default Title", entity.Title);
        Assert.True(entity.Deadline > DateTime.UtcNow);
        Assert.Equal(DateTime.UtcNow.Date, entity.CreatedAt.Date);
        Assert.Equal(TrackableEntityStatus.NotStarted, entity.Status);
        Assert.Null(entity.Description);
    }

    [Fact]
    public void Constructor_WithParameters_InitializesPropertiesCorrectly()
    {
        var title = "Test Entity";
        var deadline = DateTime.UtcNow.AddDays(10);
        var description = "Test Description";

        var entity = new TestTrackableEntity(title, deadline, description);

        Assert.NotEqual(Guid.Empty, entity.Id);
        Assert.Equal(title, entity.Title);
        Assert.Equal(deadline, entity.Deadline);
        Assert.Equal(description, entity.Description);
        Assert.Equal(TrackableEntityStatus.NotStarted, entity.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_SetNullOrWhiteSpace_ThrowsArgumentException(string invalidTitle)
    {
        var entity = new TestTrackableEntity();

        var exception = Assert.Throws<ArgumentException>(() => entity.Title = invalidTitle);
        Assert.Equal("Title can not be empty (Parameter 'value')", exception.Message);
    }

    [Fact]
    public void Title_SetTooLong_ThrowsArgumentException()
    {
        var entity = new TestTrackableEntity();
        var longTitle = new string('a', 201);

        var exception = Assert.Throws<ArgumentException>(() => entity.Title = longTitle);
        Assert.Equal("Title can not bigger then 200 characters (Parameter 'value')", exception.Message);
    }

    [Fact]
    public void Deadline_SetInPast_ThrowsArgumentException()
    {
        var entity = new TestTrackableEntity();
        var pastDate = DateTime.UtcNow.AddHours(-1);

        var exception = Assert.Throws<ArgumentException>(() => entity.Deadline = pastDate);
        Assert.Equal("Deadline must be in future (Parameter 'value')", exception.Message);
    }

    [Fact]
    public void UpdateTitle_ValidTitle_UpdatesSuccessfully()
    {
        var entity = new TestTrackableEntity();
        var newTitle = "Updated Title";

        entity.UpdateTitle(newTitle);

        Assert.Equal(newTitle, entity.Title);
    }

    [Fact]
    public void UpdateDeadline_ValidFutureDate_UpdatesSuccessfully()
    {
        var entity = new TestTrackableEntity();
        var newDeadline = DateTime.UtcNow.AddDays(15);

        entity.UpdateDeadline(newDeadline);

        Assert.Equal(newDeadline, entity.Deadline);
    }

    [Fact]
    public void ChangeStatus_UpdatesStatus()
    {
        var entity = new TestTrackableEntity();
        var newStatus = TrackableEntityStatus.InProgress;

        entity.ChangeStatus(newStatus);

        Assert.Equal(newStatus, entity.Status);
    }

    [Fact]
    public void UpdateDescription_UpdatesDescription()
    {
        var entity = new TestTrackableEntity();
        var newDescription = "Updated Description";

        entity.UpdateDescription(newDescription);

        Assert.Equal(newDescription, entity.Description);
    }

    [Fact]
    public void UpdateDescription_Null_UpdatesToNull()
    {
        var entity = new TestTrackableEntity("Test", DateTime.UtcNow.AddDays(1), "Initial");

        entity.UpdateDescription(null);

        Assert.Null(entity.Description);
    }

}

