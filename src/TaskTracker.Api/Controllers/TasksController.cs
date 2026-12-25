using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Dtos;
using TaskTracker.Domain.Entities;
using TaskTracker.Infrastructure.Data;
using TaskTracker.Domain.Notifications;

namespace TaskTracker.Api.Controllers;

[Authorize]
[ApiController]
[Route("api")]
public class TasksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly INotificationPublisher _notifications;
    private readonly ILogger<TasksController> _logger;

    public TasksController(
        AppDbContext db, INotificationPublisher notifications, ILogger<TasksController> logger)
    {
        _db = db;
        _notifications = notifications;
        _logger = logger;
    }

    [HttpGet("projects/{projectId:int}/tasks")]
    public async Task<ActionResult<List<TaskDto>>> GetByProject(int projectId, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct))
            return NotFound();

        var tasks = await _db.Tasks
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.Id)
            .ToListAsync(ct);

        return tasks.Select(ToDto).ToList();
    }

    [HttpGet("tasks/{id:int}")]
    public async Task<ActionResult<TaskDto>> GetById(int id, CancellationToken ct)
    {
        var task = await _db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
        return task is null ? NotFound() : ToDto(task);
    }

    [HttpPost("projects/{projectId:int}/tasks")]
    public async Task<ActionResult<TaskDto>> Create(int projectId, CreateTaskRequest request, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct))
            return NotFound();

        var task = new TaskItem
        {
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Description = request.Description,
            DueDate = request.DueDate,
            CreatedAt = DateTime.UtcNow
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);
        await NotifyAsync("TaskCreated", task);

        return CreatedAtAction(nameof(GetById), new { id = task.Id }, ToDto(task));
    }

    [HttpPut("tasks/{id:int}")]
    public async Task<ActionResult<TaskDto>> Update(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
            return NotFound();

        var oldStatus = task.Status;

        task.Title = request.Title.Trim();
        task.Description = request.Description;
        task.DueDate = request.DueDate;
        task.Status = request.Status!.Value;
        await _db.SaveChangesAsync(ct);
        
        if (task.Status != oldStatus)
            await NotifyAsync("TaskStatusChanged", task);

        return ToDto(task);
    }

    [HttpPatch("tasks/{id:int}/status")]
    public async Task<ActionResult<TaskDto>> UpdateStatus(int id, UpdateTaskStatusRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
            return NotFound();
        
        var oldStatus = task.Status;

        task.Status = request.Status!.Value;
        await _db.SaveChangesAsync(ct);

        if (task.Status != oldStatus)
            await NotifyAsync("TaskStatusChanged", task);

        return ToDto(task);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("tasks/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var task = await _db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null)
            return NotFound();

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private async Task NotifyAsync(string eventType, TaskItem task)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await _notifications.PublishAsync(
                new TaskNotification(eventType, task.Id, task.ProjectId, task.Title, task.Status, DateTime.UtcNow),
                cts.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish {EventType} for task {TaskId}", eventType, task.Id);
        }
    }

    private static TaskDto ToDto(TaskItem t) =>
        new(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.DueDate, t.CreatedAt);
}