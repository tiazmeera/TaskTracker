using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos;

public record ProjectDto(int Id, string Name, string? Description, DateTime CreatedAt, int TaskCount, int DoneCount);

public record CreateProjectRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; init; }
}