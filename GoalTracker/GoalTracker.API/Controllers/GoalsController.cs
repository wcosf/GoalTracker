using GoalTracker.API.Models;
using GoalTracker.Core.Entities;
using GoalTracker.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GoalTracker.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GoalsController : ControllerBase
{
    private readonly IGoalService _goalService;

    public GoalsController(IGoalService goalService)
    {
        _goalService = goalService;
    }

    // GET: api/goals
    [HttpGet]
    public async Task<ActionResult<IEnumerable<GoalResponse>>> GetGoals()
    {
        var goals = await _goalService.GetAllGoalsAsync();
        var response = goals.Select(MapToResponse).ToList();
        return Ok(response);
    }

    // GET: api/goals/{id}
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

    // POST: api/goals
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

    // PUT: api/goals/{id}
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

    // DELETE: api/goals/{id}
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

    // GET: api/goals/{id}/tasks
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
