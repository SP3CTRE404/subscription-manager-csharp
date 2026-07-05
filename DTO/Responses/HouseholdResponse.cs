namespace SubscriptionManager.Api.DTO;

public class HouseholdResponse
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public string InviteCode { get; set; } = null!;
    public long AdminId { get; set; }
    public string AdminName { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public string? ImageUrl { get; set; }
    public List<MemberResponse> Members { get; set; } = new();
}