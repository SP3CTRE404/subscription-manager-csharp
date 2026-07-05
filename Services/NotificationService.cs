using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;
using SubscriptionManager.Api.Repositories;

namespace SubscriptionManager.Api.Services;

public class NotificationService : INotificationService
{
    private readonly NotificationRepository _notificationRepo;
    private readonly UserRepository _userRepo;
    private readonly SubscriptionRepository _subscriptionRepo;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        NotificationRepository notificationRepo,
        SubscriptionRepository subscriptionRepo,
        UserRepository userRepo,
        ILogger<NotificationService> logger
        )
    {
        _notificationRepo = notificationRepo;
        _userRepo = userRepo;
        _subscriptionRepo = subscriptionRepo;
        _logger = logger;
    }

    public async Task CreateHouseholdJoinNotificationAsync(User joinedUser, Household household)
    {
        var members = await _userRepo.GetbyHouseholdIdAsync(household.Id);
        foreach (var member in members)
        {
            if (member.Id == joinedUser.Id) continue;

            var notification = new Notification
            {
                UserId = member.Id,
                Title = "Member Joined!",
                Message = $"{joinedUser.FullName} joined your household {household.Name}",
                IsRead = false,
                CreatedAt = DateTimeOffset.Now
            };

            await _notificationRepo.AddAsync(notification);
            _logger.LogInformation("Queued household join notification for user ID {UserId}", member.Id);
        }
        await _notificationRepo.SaveChangesAsync();
    }

    public async Task CreateHouseholdLeaveNotificationAsync(User leftUser, Household household)
    {
        var members = await _userRepo.GetbyHouseholdIdAsync(household.Id);
        foreach (var member in members)
        {
            if (member.Id == leftUser.Id) continue;

            var notification = new Notification
            {
                UserId = member.Id,
                Title = "Member Left!",
                Message = $"{leftUser.FullName} left your household {household.Name}",
                IsRead = false,
                CreatedAt = DateTimeOffset.Now
            };

            await _notificationRepo.AddAsync(notification);
            _logger.LogInformation("Queued household leave notification for user ID {UserId}", member.Id);
        }
        await _notificationRepo.SaveChangesAsync();
    }

    public async Task<List<NotificationResponse>> GetPendingNotificationsAsync(long userId)
    {
        var notifications = await _notificationRepo.GetPendingByUserIdAsync(userId);
        return notifications.Select(NotificationResponse.FromNotification).ToList();
    }

    public async Task MarkAsReadAsync(long userId, long notificationId)
    {
        var notification = await _notificationRepo.GetNotificationByIdAsync(notificationId);
        if (notification == null)
        {
            throw new KeyNotFoundException("Notification not found.");
        }

        if (notification.UserId != userId)
        {
            throw new UnauthorizedAccessException("Notification does not belong to you.");
        }

        notification.IsRead = true;
        await _notificationRepo.SaveChangesAsync();

        _logger.LogInformation("Marked notification {NotificationId} as read for user {UserId}", notificationId, userId);
    }
    public async Task CheckAndSendNotificationsAsync()
    {
        _logger.LogInformation("Starting daily check for upcoming and overdue subscription payments.");
        var allSubscriptions = await _subscriptionRepo.GetAllActiveAsync();

        foreach (var sub in allSubscriptions)
        {
            if (!sub.NextBillingDate.HasValue) continue;
            if (sub.User == null) continue;

            string timeZoneStr = sub.User.TimeZone ?? "UTC";
            TimeZoneInfo zoneInfo;
            try
            {
                zoneInfo = TimeZoneInfo.FindSystemTimeZoneById(timeZoneStr);
            } 
            catch (TimeZoneNotFoundException)
            {
                _logger.LogWarning("Invalid timezone '{TimeZone}' for user {UserId}. Falling back to UTC.", timeZoneStr, sub.User.Id);
                zoneInfo = TimeZoneInfo.Utc;
            }

            var userLocalTime = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zoneInfo);
            var userToday = DateOnly.FromDateTime(userLocalTime.DateTime);
            long daysUntilBilling = sub.NextBillingDate.Value.DayNumber - userToday.DayNumber;

            if (daysUntilBilling < 3 && daysUntilBilling > 0)
            {
                await NotifyUserAsync(sub, (int)daysUntilBilling, "Upcoming");
            }
            else if (daysUntilBilling == 0)
            {
                await NotifyUserAsync(sub, 0, "Due Today");
            }
            else if (daysUntilBilling < 0 && sub.IsAutoPay == false)
            {
                if (daysUntilBilling == -1 || Math.Abs(daysUntilBilling) % 2 == 0)
                {
                    await NotifyUserAsync(sub, (int)daysUntilBilling, "OVERDUE");
                }
            }
        }
        await _notificationRepo.SaveChangesAsync();
        _logger.LogInformation("Finished daily check for subscription payments.");
    }

    private async Task NotifyUserAsync(Subscription sub, int daysLeft, string type)
    {
        string message;
        bool isAuto = sub.IsAutoPay;
        string action = isAuto ? "will automatically charge" : "requires a manual payment of";

        if (type == "Due Today")
        {
            message = $"Your subscription for '{sub.ServiceName}' ({sub.Currency}{sub.Amount}) is DUE TODAY.";
        }
        else if (type == "OVERDUE")
        {
            int overdueDays = Math.Abs(daysLeft);
            string plural = overdueDays == 1 ? "" : "s";
            message = $"URGENT: Your manual subscription for '{sub.ServiceName}' ({sub.Currency}{sub.Amount}) is OVERDUE by {overdueDays} day{plural}. Please mark it as paid.";
        }
        else
        {
            string plural = daysLeft == 1 ? "" : "s";
            message = $"Your subscription for '{sub.ServiceName}' {action} {sub.Currency}{sub.Amount} on {sub.NextBillingDate} (in {daysLeft} day{plural}).";
        }

        var notification = new Notification
        {
            UserId = sub.UserId,
            Title = type,
            Message = message,
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _notificationRepo.AddAsync(notification);
    }
}
