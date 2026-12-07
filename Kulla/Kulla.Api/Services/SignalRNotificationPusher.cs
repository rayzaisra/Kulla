using Microsoft.AspNetCore.SignalR;

using Kulla.Application.DTOs.Notification;
using Kulla.Application.Interfaces;
using Kulla.Api.Hubs;

namespace Kulla.Api.Services;

public class SignalRNotificationPusher : INotificationPusher
{
    private readonly IHubContext<UserHub> _hub;

    public SignalRNotificationPusher(IHubContext<UserHub> hub) => _hub = hub;

    public Task PushAsync(string userId, NotificationDto notification)
        => _hub.Clients.Group(userId).SendAsync("ReceiveNotification", notification);
}
