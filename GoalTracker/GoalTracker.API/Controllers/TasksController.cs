using GoalTracker.API.Models;
using GoalTracker.Core.Interfaces;
using GoalTracker.Core.Entities;
using Microsoft.AspNetCore.Mvc;

namespace GoalTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    // GET: api/tasks
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaskResponse>>> GetTasks()
    {
        var tasks = await _taskService.GetAllTasksAsync();
        var response = tasks.Select(MapToResponse).ToList();
        return Ok(response);
    }

    // GET: api/tasks/{id}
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

    // POST: api/tasks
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

    // PUT: api/tasks/{id}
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

    // PATCH: api/tasks/{id}/status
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

    // DELETE: api/tasks/{id}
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

    // GET: api/tasks/goal/{goalId}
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