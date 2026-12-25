using Microsoft.Extensions.Logging;
using TaskTracker.Domain.Notifications;

namespace TaskTracker.Infrastructure.Notifications;

public class LoggingNotificationPublisher : INotificationPublisher
{
    private readonly ILogger<LoggingNotificationPublisher> _logger;

    public LoggingNotificationPublisher(ILogger<LoggingNotificationPublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync(TaskNotification notification, CancellationToken ct)
    {
        _logger.LogInformation("Notification published: {Notification}", notification);
        return Task.CompletedTask;
    }
}