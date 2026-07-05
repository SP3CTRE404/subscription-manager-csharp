using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.DTO;

public class NotificationResponse
{
    public long Id { get; set; }
    
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public static NotificationResponse FromNotification(Notification notification)
    {
        return new NotificationResponse
        {
            Id = notification.Id,
            Title = notification.Title ?? string.Empty,
            Message = notification.Message ?? string.Empty,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt
        };
    }
}