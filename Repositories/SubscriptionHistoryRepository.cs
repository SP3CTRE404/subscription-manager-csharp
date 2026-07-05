using Microsoft.EntityFrameworkCore;
using SubscriptionManager.Api.Data;
using SubscriptionManager.Api.models; 

namespace SubscriptionManager.Api.Repositories;

public class SubscriptionHistoryRepository(AppDbContext context)
{
    public async Task<List<SubscriptionHistory>> GetBySubscriptionIdAsync(long subscriptionId)
    {
        return await context.SubscriptionHistories
            .Include(sh => sh.Subscription)
            .Where(sh => sh.SubscriptionId == subscriptionId)
            .OrderByDescending(sh => sh.PaymentDate)
            .ToListAsync();
    }

    public async Task<List<SubscriptionHistory>> GetByUserIdAsync(long userId)
    {
        return await context.SubscriptionHistories
            .Include(sh => sh.Subscription) // Eagerly loads the Parent Subscription row to populate ServiceName getters
            .Where(sh => sh.Subscription != null && sh.Subscription.UserId == userId)
            .OrderByDescending(sh => sh.PaymentDate) // Enforces clean reverse-chronological activity sequencing
            .ToListAsync();
    }

    public async Task DeleteBySubscriptionIdAsync(long subscriptionId)
    {
        var historyItems = await context.SubscriptionHistories
            .Where(sh => sh.SubscriptionId == subscriptionId)
            .ToListAsync();
    
        if (historyItems.Any())
        {
            context.SubscriptionHistories.RemoveRange(historyItems);
            await context.SaveChangesAsync(); // Flushes changes safely down the pipeline channel
        }
    }

    public async Task DeleteByUserIdAsync(long userId)
    {
        var historyItems = await context.SubscriptionHistories
            .Include(sh => sh.Subscription)
            .Where(sh => sh.Subscription != null && sh.Subscription.UserId == userId)
            .ToListAsync();

        if (historyItems.Any())
        {
            context.SubscriptionHistories.RemoveRange(historyItems);
            await context.SaveChangesAsync();
        }
    }

    public async Task AddAsync(SubscriptionHistory history)
    {
        await context.SubscriptionHistories.AddAsync(history);
        await context.SaveChangesAsync(); // Production constraint: Assures data persists to disk instantly
    }

    public async Task SaveChangesAsync()
    {
        await context.SaveChangesAsync();
    }
}