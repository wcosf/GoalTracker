using System.ComponentModel.DataAnnotations;
using GoalTracker.Core.Entities;

namespace GoalTracker.API.Models
{
    public class CreateGoalsRequest
    {
        [Required, MinLength(3), MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required]
        [FutureDate]
        public DateTime Deadline { get; set; }
    }

    public class UpdateGoalRequest
    {
        [MinLength(3), MaxLength(200)]
        public string? Title { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }

        [FutureDate]
        public DateTime? Deadline { get; set; }
    }

    public class CreateTaskRequest
    {
        [Required, MinLength(3), MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required]
        public DateTime Deadline { get; set; }

        public Guid? GoalId { get; set; }
    }

    public class UpdateTaskRequest
    {
        [MinLength(3), MaxLength(200)]
        public string? Title { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }

        public DateTime? Deadline { get; set; }
        public Guid? GoalId { get; set; }
        public TrackableEntityStatus? Status { get; set; }
    }

    public class UpdateTaskStatusRequest
    {
        [Required]
        public TrackableEntityStatus Status { get; set; }
    }

    public class GoalResponse
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public TrackableEntityStatus Status { get; set; } = TrackableEntityStatus.NotStarted;
        public double Progress { get; set; }
        public DateTime Deadline { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<TaskShortResponse> Tasks { get; set; } = new();

        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
    }

    public class TaskResponse
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public TrackableEntityStatus Status { get; set; } = TrackableEntityStatus.NotStarted;
        public DateTime Deadline { get; set; }
        public DateTime CreatedAt { get; set; }

        public Guid? GoalId { get; set; }
        public string? GoalTitle { get; set; }
    }

    public class TaskShortResponse
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public TrackableEntityStatus Status { get; set; } = TrackableEntityStatus.NotStarted;
        public DateTime Deadline { get; set; }
    }

    public class FutureDateAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is DateTime date && date <= DateTime.UtcNow)
                return new ValidationResult("Deadline must be in future");
            return ValidationResult.Success;
        }
    }
}
