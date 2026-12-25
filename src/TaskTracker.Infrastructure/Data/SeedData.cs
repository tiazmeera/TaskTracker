using Microsoft.EntityFrameworkCore;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Infrastructure.Data;

public static class SeedData
{
    private static readonly DateTime SeedDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>().HasData(
            new Project { Id = 1, Name = "Website Redesign", Description = "Refresh the company website", CreatedAt = SeedDate },
            new Project { Id = 2, Name = "Mobile App", Description = "First release of the mobile app", CreatedAt = SeedDate }
        );

        modelBuilder.Entity<TaskItem>().HasData(
            new TaskItem { Id = 1, ProjectId = 1, Title = "Design homepage mockup", Status = TaskItemStatus.Done, CreatedAt = SeedDate },
            new TaskItem { Id = 2, ProjectId = 1, Title = "Build contact form", Status = TaskItemStatus.InProgress, CreatedAt = SeedDate },
            new TaskItem { Id = 3, ProjectId = 2, Title = "Set up login screen", Status = TaskItemStatus.Todo, CreatedAt = SeedDate },
            new TaskItem { Id = 4, ProjectId = 2, Title = "Write release notes", Status = TaskItemStatus.Todo, CreatedAt = SeedDate }
        );
    }
}