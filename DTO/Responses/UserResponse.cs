using System.Text.Json.Serialization;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.DTO;

public class UserResponse
{
    public long Id { get; set; }
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ProfilePicture { get; set; }

    [JsonPropertyName("currencySymbol")]
    public string? CurrencySymbol { get; set; }
    
    [JsonPropertyName("country")]
    public string? Country { get; set; }
    public long? HouseholdId { get; set; }
    public string? HouseholdName { get; set; }
    public bool HouseholdAdmin { get; set; }
    
    public DateOnly? DateOfBirth { get; set; }

    public static UserResponse FromUser(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            ProfilePicture = user.ProfilePicture,
            CurrencySymbol = user.CurrencySymbol,
            Country = user.Country,
            DateOfBirth = user.DateOfBirth,
            HouseholdId = user.HouseholdId,
            HouseholdName = user.Household?.Name,
            HouseholdAdmin = user.Household?.AdminId == user.Id
        };
    }
}