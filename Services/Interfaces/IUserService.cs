using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Services;

public interface IUserService
{
    Task<User> RegisterUserAsync(
        string email,
        string password,
        string fullName,
        DateOnly dateOfBirth,
        bool createHousehold,
        string householdName,
        string currencySymbol,
        string country);

    Task<User> UpdateProfileAsync(User user, ProfileUpdateRequest request);

    Task ChangePasswordAsync(User user, String currentPassword, String newPassword);
    Task ResetPasswordAsync(User user, string newPassword);

    Task DeleteUserAsync(long userId);

    Task<User?> FindByIdAsync(long id);
    Task<User?> FindByEmailAsync(string email);
}