namespace SubscriptionManager.Api.DTO;

public class RegisterRequest
{
    public required string Email { get; set; }
    public required string Password { get; set; }
    public required string FullName { get; set; }
    
    public DateOnly DateOfBirth { get; set; } 
    
    public bool CreateHousehold { get; set; }
    public string? HouseholdName { get; set; }
    public string? CurrencySymbol { get; set; }
    public string? Country { get; set; }
}