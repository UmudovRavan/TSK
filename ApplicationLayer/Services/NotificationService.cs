using Contract.Services;
using Domain.Entities;
using Domain.Repositories;
using Microsoft.AspNetCore.SignalR;
using Presentation.Hubs;
using System.Text.Json;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _repository;
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationService(INotificationRepository repository, IHubContext<NotificationHub> hub)
    {
        _repository = repository;
        _hub = hub;
    }

    public async Task NotifyTaskAssignedAsync(string userId, string taskTitle, int taskId)
    {
        var message = $"Yeni task: {taskTitle} təyin olundu";

        var notification = new Notification
        {
            UserId = userId,
            Message = message,
            RelatedTaskId = taskId, // buraya əlavə etdik
            IsRead = false,
            CreateAt = DateTime.UtcNow
        };

        await _repository.AddAsync(notification);

        await _hub.Clients.User(userId)
            .SendAsync("ReceiveNotification", new
            {
                message,
                taskId
            });
    }

    public async Task NotifyMentionsAsync(Dictionary<string, string> userMessages, int taskId)
    {
        if (userMessages == null || !userMessages.Any()) return;

        var notifications = userMessages
            .Select(kv => new Notification
            {
                UserId = kv.Key,
                Message = kv.Value,
                IsRead = false,
                RelatedTaskId = taskId,
                CreateAt = DateTime.UtcNow
            })
            .ToList();

        await _repository.AddRangeAsync(notifications);
       
        var tasks = userMessages
            .Select(kv =>
            {
                var userId = kv.Key.ToLower();
                var payload = JsonSerializer.Serialize(new { message = kv.Value, taskId });
                return _hub.Clients.User(userId).SendAsync("ReceiveNotification", payload);
            })
            .ToList();

        await Task.WhenAll(tasks);
    }


    public async Task<List<Notification>> GetMyNotificationsAsync(string userId)
    {
        return await _repository.GetUserNotificationsAsync(userId);
    }

    public async Task MarkReadAsync(int id)
    {
        await _repository.MarkAsReadAsync(id);
    }
}

