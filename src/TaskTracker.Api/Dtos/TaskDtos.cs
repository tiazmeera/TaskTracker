using System.ComponentModel.DataAnnotations;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Api.Dtos;

public record TaskDto(
    int Id, int ProjectId, string Title, string? Description,
    TaskItemStatus Status, DateTime? DueDate, DateTime CreatedAt);

public record CreateTaskRequest
{
    [Required, StringLength(200)]
    public string Title { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; init; }

    public DateTime? DueDate { get; init; }
}

public record UpdateTaskRequest : CreateTaskRequest
{
    [Required]
    public TaskItemStatus? Status { get; init; }
}

public record UpdateTaskStatusRequest
{
    [Required]
    public TaskItemStatus? Status { get; init; }
}