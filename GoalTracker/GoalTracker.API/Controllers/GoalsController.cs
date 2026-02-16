using GoalTracker.API.Models;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GoalTracker.API.Controllers;

/// <summary>
/// Manages goals in the Goal Tracker system.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class GoalsController : ControllerBase
{
    private readonly IGoalService _goalService;

    public GoalsController(IGoalService goalService)
    {
        _goalService = goalService;
    }

    /// <summary>
    /// Retrieves all goals.
    /// </summary>
    /// <returns>List of goals</returns>
    /// <response code="200">Successfully retrieved goals list</response>
    /// <remarks>
    /// Sample request: 
    /// 
    ///     GET /api/goals
    ///     
    /// </remarks>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<GoalResponse>>> GetGoals()
    {
        var goals = await _goalService.GetAllGoalsAsync();
        var response = goals.Select(MapToResponse).ToList();
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a specific goal by ID.
    /// </summary>
    /// <param name="id">Goal unique identifier</param>
    /// <returns>Detailed goal information</returns>
    /// <response code="200">Goal found successfully</response>
    /// <response code="404">Goal with specified ID not found</response>
    /// <remarks>
    /// Sample request: 
    /// 
    ///     GET /api/goals/3fa85f64-5717-4562-b3fc-2c963f66afa6
    ///     
    /// </remarks>
    [HttpGet("{id}")]
    public async Task<ActionResult<GoalResponse>> GetGoal(Guid id)
    {
        var goal = await _goalService.GetGoalByIdAsync(id);
        if (goal == null)
        {
            return NotFound();
        }
        var response = MapToResponse(goal);
        return Ok(response);
    }

    /// <summary>
    /// Creates a new goal.
    /// </summary>
    /// <param name="request">Goal creation data</param>
    /// <returns>Created goal</returns>
    /// <response code="201">Goal successfully created</response>
    /// <response code="400">Invalid data or business rule violation</response>
    /// <remarks>
    /// Sample request:
    /// 
    ///     POST /api/goals
    ///     {
    ///        "title": "Learn English",
    ///        "description": "Complete course",
    ///        "deadline": "2026-12-31T00:00:00Z"
    ///     }
    /// 
    /// Validation rules:
    /// - Title cannot be empty
    /// - Deadline cannot be in the past
    /// </remarks>
    [HttpPost]
    public async Task<ActionResult<GoalResponse>> CreateGoal([FromBody] CreateGoalsRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var goal = await _goalService.CreateGoalAsync(request.Title, request.Deadline, request.Description);
            var response = MapToResponse(goal);
            return CreatedAtAction(nameof(GetGoal), new { id = goal.Id }, response);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Updates an existing goal.
    /// </summary>
    /// <param name="id">Goal identifier</param>
    /// <param name="request">Update data</param>
    /// <returns>Operation status</returns>
    /// <response code="204">Goal successfully updated</response>
    /// <response code="400">Invalid data</response>
    /// <response code="404">Goal not found</response>
    /// <remarks>
    /// All fields are optional
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/goals/3fa85f64-5717-4562-b3fc-2c963f66afa6
    ///     {
    ///        "title": "Updated Title",
    ///        "deadline": "2026-06-10T00:00:00Z"
    ///     }
    /// </remarks>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateGoal(Guid id, [FromBody] UpdateGoalRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var goal = await _goalService.UpdateGoalAsync(id, request.Title, request.Description, request.Deadline);

        if (goal == null)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Deletes a goal (soft delete).
    /// </summary>
    /// <param name="id">Goal identifier</param>
    /// <returns>Operation status</returns>
    /// <response code="204">Goal successfully deleted</response>
    /// <response code="404">Goal not found</response>
    /// <remarks>
    /// Sample request:
    /// 
    ///     DELETE /api/goals/3fa85f64-5717-4562-b3fc-2c963f66afa6
    ///     
    /// When a goal is deleted:
    /// - Goal is marked as deleted (Status = Deleted)
    /// - All associated tasks are also marked as deleted 
    /// - Tasks are unlinked from the goal
    /// - Data remains in the database (soft delete)
    /// </remarks>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteGoal(Guid id)
    {
        var deleted = await _goalService.DeleteGoalAsync(id);
        if (!deleted)
        {
            return NotFound();

        }
        return NoContent();
    }

    /// <summary>
    /// Retrieves all tasks associated with a goal.
    /// </summary>
    /// <param name="id">Goal identifier</param>
    /// <returns>List of tasks</returns>
    /// <response code="200">Tasks list retrieved successfully</response>
    /// <response code="404">Goal not found</response>
    /// <remarks>
    /// Sample request:
    /// 
    ///     GET /api/goals/3fa85f64-5717-4562-b3fc-2c963f66afa6/tasks
    ///
    /// </remarks>    
    [HttpGet("{id}/tasks")]
    public async Task<ActionResult<IEnumerable<TaskResponse>>> GetGoalTasks(Guid id)
    {
        var goal = await _goalService.GetGoalByIdAsync(id);
        if (goal == null)
        {
            return NotFound();
        }
        var tasks = await _goalService.GetGoalTasksAsync(id);
        var response = tasks.Select(MapToTaskResponse).ToList();
        return Ok(response);
    }

    private GoalResponse MapToResponse(Goal goal)
    {
        var tasks = goal.Tasks ?? new List<TaskItem>();

        return new GoalResponse
        {
            Id = goal.Id,
            Title = goal.Title,
            Description = goal.Description,
            Status = goal.Status,
            Progress = goal.Progress,
            Deadline = goal.Deadline,
            CreatedAt = goal.CreatedAt,
            Tasks = tasks.Select(t => new TaskShortResponse
            {
                Id = t.Id,
                Title = t.Title,
                Status = t.Status,
                Deadline = t.Deadline
            }).ToList(),
            TotalTasks = tasks.Count,
            CompletedTasks = tasks.Count(t => t.Status == TrackableEntityStatus.Completed)
        };
    }

    private TaskResponse MapToTaskResponse(TaskItem task)
    {
        return new TaskResponse
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status,
            Deadline = task.Deadline,
            CreatedAt = task.CreatedAt,
            GoalId = task.LinkedGoalId,
            GoalTitle = task.LinkedGoal?.Title
        };
    }

}
