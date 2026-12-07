using Kulla.Application.DTOs.Notification;

namespace Kulla.Application.Interfaces.Queries;

public interface INotificationQueryService
{
    Task<List<NotificationDto>> GetRecentAsync(
        string userId,
        int top = 20,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
