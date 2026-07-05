using Microsoft.EntityFrameworkCore;
using SubscriptionManager.Api.Data;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Repositories;

public class SubscriptionRepository(AppDbContext context)
{
    public async Task<Subscription?> GetByIdAsync(long id)
    {
        return await context.Subscriptions
            .Include(s => s.User) 
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<List<Subscription>> GetByUserIdAsync(long userId)
    {
        return await context.Subscriptions
            .Where(s => s.UserId == userId)
            .ToListAsync();
    }

    public async Task<List<Subscription>> GetAllActiveAsync()
    {
        // Includes the User so the NotificationService can read the user's TimeZone!
        return await context.Subscriptions
            .Include(s => s.User) 
            .Where(s => s.Status == SubscriptionStatus.Active)
            .ToListAsync();
    }

    public async Task DeleteByUserIdAsync(long userId)
    {
        var items = await context.Subscriptions
            .Where(s => s.UserId == userId)
            .ToListAsync();
        context.Subscriptions.RemoveRange(items);
    }

    public void Delete(Subscription subscription)
    {
        context.Subscriptions.Remove(subscription);
    }

    public async Task UpdateAsync(Subscription subscription)
    {
        context.Subscriptions.Update(subscription);
        await context.SaveChangesAsync();
    }

    public async Task AddAsync(Subscription subscription)
    {
        await context.Subscriptions.AddAsync(subscription);
    }
    
    public async Task SaveChangesAsync()
    {
        await context.SaveChangesAsync();
    }
}
