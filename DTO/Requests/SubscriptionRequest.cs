using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.DTO;

public class SubscriptionRequest
{
    public string ServiceName { get; set; } = null!;
    public decimal Amount { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public int? CustomIntervalDays { get; set; }
    public CustomIntervalUnit? CustomIntervalUnit { get; set; }
    public DateOnly PurchaseDate { get; set; }
    public DateOnly? NextBillingDate { get; set; }
    public bool? IsAutoPay { get; set; }
    public string Currency { get; set; } = "₹";
    public long? UserId { get; set; }
    public long? HouseholdId { get; set; }
}