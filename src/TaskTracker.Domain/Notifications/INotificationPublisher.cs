using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.Notifications;

public record TaskNotification(
    string EventType, int TaskId, int ProjectId, string Title,
    TaskItemStatus Status, DateTime OccurredAt);

public interface INotificationPublisher
{
    Task PublishAsync(TaskNotification notification, CancellationToken ct);
}