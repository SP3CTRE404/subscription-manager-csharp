using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;
using SubscriptionManager.Api.Repositories;

namespace SubscriptionManager.Api.Services;

public class HouseholdService : IHouseholdService
{
    private readonly HouseholdRepository _householdRepo;
    private readonly UserRepository _userRepo;
    private readonly INotificationService _notificationService;
    private readonly ILogger<HouseholdService> _logger;

    public HouseholdService(
        HouseholdRepository householdRepo,
        UserRepository userRepo,
        INotificationService notificationService,
        ILogger<HouseholdService> logger)
    {
        _householdRepo = householdRepo;
        _userRepo = userRepo;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<Household> CreateHouseholdAsync(long userId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Household name is required.");
        }

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        if (user.HouseholdId != null)
        {
            throw new InvalidOperationException("User already belongs to a household.");
        }

        var household = new Household
        {
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow, // Matches model's DateTimeOffset
            AdminId = userId,
            InviteCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper()
        };

        await _householdRepo.AddAsync(household);
        await _householdRepo.SaveChangesAsync();

        user.HouseholdId = household.Id;
        await _userRepo.SaveChangesAsync();

        return household;
    }

    public async Task<Household?> GetHouseholdDetailsAsync(long householdId)
    {
        return await _householdRepo.GetByIdAsync(householdId);
    }

    public async Task<bool> JoinHouseholdWithCodeAsync(string inviteCode, long userId)
    {
        if (string.IsNullOrWhiteSpace(inviteCode))
        {
            throw new ArgumentException("Invite code is required.");
        }

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        if (user.HouseholdId != null)
        {
            throw new InvalidOperationException("User already belongs to a household.");
        }

        var household = await _householdRepo.GetByInviteCodeAsync(inviteCode.ToUpper());
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        user.HouseholdId = household.Id;
        await _userRepo.SaveChangesAsync();
        await _notificationService.CreateHouseholdJoinNotificationAsync(user, household);
        return true;
    }

    public async Task LeaveHouseholdAsync(long userId)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        if (user.HouseholdId == null)
        {
            throw new InvalidOperationException("User does not belong to any household.");
        }

        var household = await _householdRepo.GetByIdAsync(user.HouseholdId.Value);
        if (household != null && household.AdminId == user.Id)
        {
            throw new InvalidOperationException("You are the admin. Transfer admin role to another member before leaving.");
        }

        user.HouseholdId = null;
        await _userRepo.SaveChangesAsync();
        if (household != null)
        {
            await _notificationService.CreateHouseholdLeaveNotificationAsync(user, household);
        }
    }

    public async Task TransferAdminAsync(long currentAdminId, long newAdminId)
    {
        var currentAdmin = await _userRepo.GetByIdAsync(currentAdminId);
        var newAdmin = await _userRepo.GetByIdAsync(newAdminId);

        if (currentAdmin == null || newAdmin == null)
        {
            throw new KeyNotFoundException("One or both users not found.");
        }

        if (currentAdmin.HouseholdId != newAdmin.HouseholdId || currentAdmin.HouseholdId == null)
        {
            throw new InvalidOperationException("Both users must belong to the same household.");
        }

        var household = await _householdRepo.GetByIdAsync(currentAdmin.HouseholdId.Value);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        if (household.AdminId != currentAdmin.Id)
        {
            throw new InvalidOperationException("Current user is not the admin of the household.");
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        int age = today.Year - newAdmin.DateOfBirth.Year;

        if (newAdmin.DateOfBirth > today.AddYears(-age))
        {
            age--;
        }

        if (age < 18)
        {
            throw new InvalidOperationException("Users under 18 cannot be household administrators.");
        }

        household.AdminId = newAdmin.Id;
        await _householdRepo.SaveChangesAsync();
    }

    public async Task DeleteHouseholdAsync(long householdId, long userId)
    {
        var household = await _householdRepo.GetHouseholdWithMembersAsync(householdId);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found,");
        }

        if (household.AdminId != userId)
        {
            throw new UnauthorizedAccessException("You need Admin Privelages to delete this household");
        }

        foreach (var member in household.Members)
        {
            member.HouseholdId = null;
        }
        await _userRepo.SaveChangesAsync();

        _householdRepo.Delete(household);
        await _householdRepo.SaveChangesAsync();
    }

    public async Task RemoveMemberByIdAsync(long householdId, long adminId, long userId)
    {
        var household = await _householdRepo.GetHouseholdWithMembersAsync(householdId);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        if (household.AdminId != adminId)
        {
            throw new UnauthorizedAccessException("You need Admin Privelages to remove this member");
        }

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        if (adminId == userId)
        {
            throw new InvalidOperationException("You cannot remove yourself. Use the leave household option instead.");
        }

        if (user.HouseholdId != householdId)
        {
            throw new InvalidOperationException("This user is not a member of your household.");
        }

        user.HouseholdId = null;
        await _userRepo.SaveChangesAsync();
        await _notificationService.CreateHouseholdLeaveNotificationAsync(user, household);
    }

    public async Task EditHouseholdNameAsync(long householdId, long adminId, string newName)
    {
        var household = await _householdRepo.GetHouseholdWithMembersAsync(householdId);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        if (household.AdminId != adminId)
        {
            throw new UnauthorizedAccessException("You need Admin Privelages to change household name.");
        }

        if (string.IsNullOrWhiteSpace(newName))
        {
            throw new ArgumentException("Household name cannot be empty.");
        }

        household.Name = newName;

        await _householdRepo.SaveChangesAsync();
    }

    public async Task EditHouseholdPictureAsync(long householdId, long adminId, string newPicture)
    {
        var household = await _householdRepo.GetHouseholdWithMembersAsync(householdId);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        if (household.AdminId != adminId)
        {
            throw new UnauthorizedAccessException("You need Admin Privelages to change household picture.");
        }

        household.HouseholdPicture = newPicture;

        await _householdRepo.SaveChangesAsync();
    }

    public async Task RegenInviteCodeAsync(long householdId, long adminId)
    {
        var household = await _householdRepo.GetHouseholdWithMembersAsync(householdId);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        if (household.AdminId != adminId)
        {
            throw new UnauthorizedAccessException("Only the admin can regenerate the invite code.");
        }

        household.InviteCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

        await _householdRepo.SaveChangesAsync();
    }

    public async Task<List<MemberResponse>> GetMembersAsync(long householdId)
    {
        var household = await _householdRepo.GetHouseholdWithMembersAsync(householdId);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        return household.Members.Select(m => new MemberResponse
        {
            Id = m.Id,
            FullName = m.FullName,
            Email = m.Email,
            Role = household.AdminId == m.Id ? "ADMIN" : "MEMBER",
            ProfilePicture = m.ProfilePicture,
            DateOfBirth = m.DateOfBirth
        }).ToList();
    }

    public async Task<HouseholdResponse> GetHouseholdForUserAsync(long userId)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        if (user.HouseholdId == null)
        {
            throw new KeyNotFoundException("User does not belong to any household.");
        }

        var household = await _householdRepo.GetHouseholdWithMembersAsync(user.HouseholdId.Value);
        if (household == null)
        {
            throw new KeyNotFoundException("Household not found.");
        }

        var adminUser = household.Members.FirstOrDefault(m => m.Id == household.AdminId);
        string adminName = adminUser?.FullName ?? "Unknown Admin";

        return new HouseholdResponse
        {
            Id = household.Id,
            Name = household.Name,
            InviteCode = household.InviteCode,
            AdminId = household.AdminId,
            AdminName = adminName,
            CreatedAt = household.CreatedAt,
            ImageUrl = household.HouseholdPicture,
            Members = household.Members.Select(m => new MemberResponse
            {
                Id = m.Id,
                FullName = m.FullName,
                Email = m.Email,
                Role = household.AdminId == m.Id ? "ADMIN" : "MEMBER",
                ProfilePicture = m.ProfilePicture,
                DateOfBirth = m.DateOfBirth
            }).ToList()
        };
    }
}
