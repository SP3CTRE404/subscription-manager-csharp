namespace SubscriptionManager.Api.DTO;

public class ProfileUpdateRequest 
{
    public string? FullName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ProfilePicture { get; set; }
    public string? CurrencySymbol { get; set; }
    public string? Country { get; set; }
}