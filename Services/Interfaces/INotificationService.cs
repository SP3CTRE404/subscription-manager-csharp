using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Services;

public interface INotificationService
{
    Task CreateHouseholdJoinNotificationAsync(User joinedUser, Household household);
    Task CreateHouseholdLeaveNotificationAsync(User leftUser, Household household);
    Task<List<NotificationResponse>> GetPendingNotificationsAsync(long userId);
    Task MarkAsReadAsync(long userId, long notificationId);
    Task CheckAndSendNotificationsAsync();
}
