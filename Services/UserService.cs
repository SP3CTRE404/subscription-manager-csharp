using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;
using SubscriptionManager.Api.Repositories;

namespace SubscriptionManager.Api.Services;

public class UserService : IUserService
{
    private readonly UserRepository _userRepo;
    private readonly HouseholdRepository _householdRepo;
    private readonly SubscriptionRepository _subscriptionRepo;
    private readonly SubscriptionHistoryRepository _historyRepo;
    private readonly ILogger<UserService> _logger;

    public UserService(
        UserRepository userRepo,
        HouseholdRepository householdRepo,
        SubscriptionRepository subscriptionRepo,
        SubscriptionHistoryRepository historyRepo,
        ILogger<UserService> logger
        )
    {
        _householdRepo = householdRepo;
        _userRepo = userRepo;
        _subscriptionRepo = subscriptionRepo;
        _historyRepo = historyRepo;
        _logger = logger;
    }


    public async Task<User?> FindByEmailAsync(string email)
    {
        return await _userRepo.GetByEmailAsync(email);
    }

    public async Task<User?> FindByIdAsync(long id)
    {
        return await _userRepo.GetByIdAsync(id);
    }
    public async Task<User> RegisterUserAsync(string email,
                             string password,
                             string fullName,
                             DateOnly dateOfBirth,
                             bool createHousehold,
                             string householdName,
                             string currencySymbol,
                             string country)
    {
        if (await _userRepo.ExistsByEmailAsync(email))
        {
            throw new InvalidOperationException("User Already Exists.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (createHousehold && today < dateOfBirth.AddYears(18))
        {
            throw new ArgumentException("Users under 18 years of age cannot create a Household. Please ask a parent or guardian to create a household and invite you.");
        }
        if (!IsValidPassword(password))
        {
            throw new ArgumentException("Password must be at least 8 characters long, contain at least one uppercase letter, and at least one special character.");
        }

        var user = new User
        {
            Email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(password), // Hashes credentials safely
            FullName = fullName,
            DateOfBirth = dateOfBirth,
            CreatedAt = DateTimeOffset.UtcNow,
            CurrencySymbol = !string.IsNullOrWhiteSpace(currencySymbol) ? currencySymbol : "₹",
            Country = country,
            TimeZone = "UTC"
        };

        await _userRepo.AddAsync(user);
        await _userRepo.SaveChangesAsync();

        if (createHousehold)
        {
            if (string.IsNullOrWhiteSpace(householdName))
            {
                throw new ArgumentException("Household name is required.");
            }

            var household = new Household
            {
                Name = householdName,
                CreatedAt = DateTimeOffset.UtcNow,
                AdminId = user.Id,
                InviteCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper()
            };

            await _householdRepo.AddAsync(household);
            await _householdRepo.SaveChangesAsync();

            user.HouseholdId = household.Id;
            await _userRepo.SaveChangesAsync();

        }
        return user;
    }

    public async Task<User> UpdateProfileAsync(User user, ProfileUpdateRequest request)
    {
        if (user == null)
        {
            throw new ArgumentNullException("User context cannot be null.");
        }

        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            user.FullName = request.FullName;
        }

        if (request.PhoneNumber != null)
        {
            user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber;
        }

        if (request.ProfilePicture != null)
        {
            user.ProfilePicture = string.IsNullOrWhiteSpace(request.ProfilePicture) ? null : request.ProfilePicture;
        }

        if (!string.IsNullOrWhiteSpace(request.CurrencySymbol))
        {
            user.CurrencySymbol = request.CurrencySymbol;
        }

        if (!string.IsNullOrWhiteSpace(request.Country))
        {
            user.Country = request.Country;
        }

        await _userRepo.SaveChangesAsync();

        return user;
    }

    public async Task ChangePasswordAsync(User user, String currentPassword, String newPassword)
    {
        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.Password))
        {
            throw new InvalidOperationException("Current password is incorrect.");
        }

        if (!IsValidPassword(newPassword))
        {
            throw new ArgumentException("New password must be at least 8 characters long, contain at least one uppercase letter, and at least one special character.");
        }

        user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _userRepo.SaveChangesAsync();
    }

    public async Task ResetPasswordAsync(User user, string newPassword)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        if (!IsValidPassword(newPassword))
        {
            throw new ArgumentException("New password must be at least 8 characters long, contain at least one uppercase letter, and at least one special character.");
        }

        user.Password = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _userRepo.SaveChangesAsync();
    }

    public async Task DeleteUserAsync(long userId)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        await _historyRepo.DeleteByUserIdAsync(userId);
        await _subscriptionRepo.DeleteByUserIdAsync(userId);

        if (user.HouseholdId.HasValue)
        {
            var household = await _householdRepo.GetHouseholdWithMembersAsync(user.HouseholdId.Value);

            if (household != null && household.AdminId == user.Id)
            {
                if (household.Members.Count <= 1)
                {
                    _householdRepo.Delete(household);
                    await _householdRepo.SaveChangesAsync();
                }
                else
                {
                    throw new InvalidOperationException("You must transfer Admin rights to another member before deleting your account.");
                }
            }
        }
        _userRepo.Delete(user);
        await _userRepo.SaveChangesAsync();
    }

    private bool IsValidPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password)) return false;

        bool hasMinimumLength = password.Length >= 8;
        bool hasUpperChar = password.Any(char.IsUpper);
        bool hasSpecialChar = password.Any(ch => !char.IsLetterOrDigit(ch));

        return hasMinimumLength && hasUpperChar && hasSpecialChar;
    }
}