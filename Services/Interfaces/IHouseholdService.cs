using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Services;

public interface IHouseholdService
{
    Task<Household?> GetHouseholdDetailsAsync(long householdId);

    Task<Household> CreateHouseholdAsync(long userId, string name);
    Task<bool> JoinHouseholdWithCodeAsync(string inviteCode, long userId);
    Task LeaveHouseholdAsync(long userId); 
    
    Task TransferAdminAsync(long currentAdminId, long newAdminId); 
    Task DeleteHouseholdAsync(long householdId, long userId); 

    Task RemoveMemberByIdAsync(long householdId, long adminId, long userId);

    Task EditHouseholdNameAsync(long householdId, long adminId, string newName);
    Task EditHouseholdPictureAsync(long householdId, long adminId, string newPicture);

    Task RegenInviteCodeAsync(long householdId, long adminId);

    Task<List<MemberResponse>> GetMembersAsync(long householdId);
    Task<HouseholdResponse> GetHouseholdForUserAsync(long userId);
}
