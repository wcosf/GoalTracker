using GoalTracker.API.Models;
using GoalTracker.Core.Interfaces;
using GoalTracker.Core.Entities;
using Microsoft.AspNetCore.Mvc;

namespace GoalTracker.API.Controllers;

/// <summary>
/// Manages tasks in the Goal Tracker system.
/// </summary>
/// <remarks>
/// When a task's status changes, the progress of the linked goal is automatically recalculated
/// </remarks>
[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    /// <summary>
    /// Retrieves all tasks.
    /// </summary>
    /// <returns>List of all tasks in the system</returns>
    /// <response code="200">Successfully retrieved tasks list</response>
    /// <remarks>
    /// Sample request:
    /// 
    ///      GET: api/tasks
    ///      
    /// </remarks>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaskResponse>>> GetTasks()
    {
        var tasks = await _taskService.GetAllTasksAsync();
        var response = tasks.Select(MapToResponse).ToList();
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a specific task by ID.
    /// </summary>
    /// <param name="id">Task identifier</param>
    /// <returns>Detailed task information</returns>
    /// <response code="200">Task found successfully</response>
    /// <response code="404">Task not found</response>
    /// <remarks>
    /// Sample request:
    /// 
    ///     GET: api/tasks/6fa85f64-5717-4562-b3fc-2c963f66afa6
    ///     
    /// </remarks>
    [HttpGet("{id}")]
    public async Task<ActionResult<TaskResponse>> GetTask(Guid id)
    {
        var task = await _taskService.GetTaskByIdAsync(id);
        if (task == null)
        {
            return NotFound();
        }
        var response = MapToResponse(task);
        return Ok(response);
    }

    /// <summary>
    /// Creates a new task.
    /// </summary>
    /// <param name="request">Task creation data</param>
    /// <returns>Created task</returns>
    /// <response code="201">Task successfully created</response>
    /// <response code="400">Invalid data or business rule violation</response>
    /// <remarks>
    /// Sample request for goal-linked task:
    /// 
    ///     POST /api/tasks
    ///     {
    ///        "title": "Learn English tenses",
    ///        "description": "Chapter 5",
    ///        "deadline": "2026-10-01T00:00:00Z",
    ///        "goalId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
    ///     }
    /// 
    /// Business rules:
    /// - If task is linked to a goal, its deadline cannot exceed goal's deadline
    /// - Deadline cannot be in the past
    /// - Title is required
    /// </remarks>
    [HttpPost]
    public async Task<ActionResult<TaskResponse>> CreateTask([FromBody] CreateTaskRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var task = await _taskService.CreateTaskAsync(request.Title, request.Deadline, request.Description, request.GoalId);
            var response = MapToResponse(task);
            return CreatedAtAction(nameof(GetTask), new { id = task.Id }, response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Updates an existing task.
    /// </summary>
    /// <param name="id">Task identifier</param>
    /// <param name="request">Update data</param>
    /// <returns>Operation status</returns>
    /// <response code="204">Task successfully updated</response>
    /// <response code="400">Invalid data</response>
    /// <response code="404">Task not found</response>
    /// <remarks>
    /// All fields are optional
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/tasks/6fa85f64-5717-4562-b3fc-2c963f66afa6
    ///     {
    ///        "title": "Learn English tenses (present, past, future)",
    ///        "description": "Chapter 5",
    ///        "deadline": "2026-6-01T00:00:00Z",
    ///        "goalId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
    ///     }
    ///     
    /// </remarks>
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateTask(Guid id, [FromBody] UpdateTaskRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var task = await _taskService.UpdateTaskAsync(id, request.Title, request.Description, request.Deadline, request.GoalId);
            if (task == null)
            {
                return NotFound();
            }
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Updates task status.
    /// </summary>
    /// <param name="id">Task identifier</param>
    /// <param name="request">New status</param>
    /// <returns>Operation status</returns>
    /// <response code="204">Status successfully updated</response>
    /// <response code="400">Invalid status</response>
    /// <response code="404">Task not found</response>
    /// <remarks>
    /// Available statuses:
    /// - NotStarted (0) - task hasn't been started
    /// - InProgress (1) - task is in progress
    /// - Completed (2) - task is completed
    /// - Canceled (3) - task was canceled
    /// - Fail (4) - task failed (deadline passed)
    /// - Deleted (5) - task was deleted
    /// 
    /// When task status changes, linked goal progress is automatically recalculated.
    /// 
    /// Sample request:
    /// 
    ///     PATCH /api/tasks/6fa85f64-5717-4562-b3fc-2c963f66afa6/status
    ///     {
    ///        "status": 2
    ///     }
    ///     
    /// </remarks>
    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateTaskStatus(Guid id, [FromBody] UpdateTaskStatusRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var updated = await _taskService.UpdateTaskStatusAsync(id, request.Status);
        if (!updated)
        {
            return NotFound();
        }
        return NoContent();
    }

    /// <summary>
    /// Deletes a task (soft delete).
    /// </summary>
    /// <param name="id">Task identifier</param>
    /// <returns>Operation status</returns>
    /// <response code="204">Task successfully deleted</response>
    /// <response code="404">Task not found</response>
    /// <remarks>
    /// Sample request: 
    /// 
    ///     DELETE: api/tasks/6fa85f64-5717-4562-b3fc-2c963f66afa6
    ///     
    /// Task is marked as deleted (Status = Deleted).
    /// If task was linked to a goal, goal progress is recalculated.
    /// </remarks>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTask(Guid id)
    {
        var deleted = await _taskService.DeleteTaskAsync(id);
        if (!deleted)
        {
            return NotFound();
        }
        return NoContent();
    }

    /// <summary>
    /// Retrieves all tasks for a specific goal.
    /// </summary>
    /// <param name="goalId">Goal identifier</param>
    /// <returns>List of tasks linked to the goal</returns>
    /// <response code="200">Tasks list retrieved successfully</response>
    /// <remarks>
    /// Sample request: 
    /// 
    ///     GET: api/tasks/goal/3fa85f64-5717-4562-b3fc-2c963f66afa6
    ///     
    /// Returns only tasks linked to the specified goal.
    /// Returns empty list if goal has no tasks.
    /// </remarks>
    [HttpGet("goal/{goalId}")]
    public async Task<ActionResult<IEnumerable<TaskResponse>>> GetTasksByGoal(Guid goalId)
    {
        var tasks = await _taskService.GetTasksByGoalIdAsync(goalId);
        var response = tasks.Select(MapToResponse).ToList();
        return Ok(response);
    }

    private TaskResponse MapToResponse(TaskItem task)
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