using Microsoft.EntityFrameworkCore;
using SubscriptionManager.Api.Data;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Repositories;

public class UserRepository(AppDbContext context)
{
    public async Task<User?> GetByEmailAsync(string email)
    {
        return await context.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetByIdAsync(long id)
    {
        return await context.Users
            .Include(u => u.Household)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<List<User>> GetbyHouseholdIdAsync(long householdId)
    {
        return await context.Users
        .Where(u => u.HouseholdId == householdId)
        .ToListAsync();
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        return await context.Users.AnyAsync(u => u.Email == email);
    }

    public void Delete(User user)
    {
        context.Users.Remove(user);
    }
    public async Task AddAsync(User user)
    {
        await context.Users.AddAsync(user);
    }

    public async Task SaveChangesAsync()
    {
        await context.SaveChangesAsync();
    }

}