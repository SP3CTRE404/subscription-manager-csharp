using SubscriptionManager.Api.Data;
using SubscriptionManager.Api.models;
using Microsoft.EntityFrameworkCore;

namespace SubscriptionManager.Api.Repositories;

public class HouseholdRepository(AppDbContext context)
{
    public async Task<Household?> GetByInviteCodeAsync(string inviteCode)
    {
        return await context.Households.FirstOrDefaultAsync(h => h.InviteCode == inviteCode);
    }

    public async Task<Household?> GetByIdAsync(long id)
    {
        return await context.Households.FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<Household?> GetHouseholdWithMembersAsync(long id)
    {
        return await context.Households
            .Include(h => h.Members)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public void Delete(Household household)
    {
        context.Households.Remove(household);
    }

    public async Task AddAsync(Household household)
    {
        await context.Households.AddAsync(household);
    }

    public async Task SaveChangesAsync()
    {
        await context.SaveChangesAsync();
    }
}