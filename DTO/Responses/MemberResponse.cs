namespace SubscriptionManager.Api.DTO;

public class MemberResponse
{
    public long Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Role { get; set; } = null!; // "ADMIN" or "MEMBER"
    public string? ProfilePicture { get; set; }
    public DateOnly DateOfBirth { get; set; }
}