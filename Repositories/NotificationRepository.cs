using Microsoft.EntityFrameworkCore;
using SubscriptionManager.Api.Data;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Repositories;

public class NotificationRepository(AppDbContext context)
{
    public async Task<Notification?> GetNotificationByIdAsync(long Id)
    {
        return await context.Notifications.FirstOrDefaultAsync(n => n.Id == Id);
    }
    public async Task<List<Notification>> GetPendingByUserIdAsync(long userId)
    {
        return await context.Notifications
            .Where(n => n.UserId == userId && n.IsRead == false)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }
    
    public async Task AddAsync(Notification notification)
    {
        await context.Notifications.AddAsync(notification);
    }

    public async Task SaveChangesAsync()
    {
        await context.SaveChangesAsync();
    }
}