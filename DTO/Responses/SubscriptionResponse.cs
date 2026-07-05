using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.DTO;

public class SubscriptionResponse
{
    public long Id { get; set; }
    public string ServiceName { get; set; } = null!;
    public decimal Amount { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public DateOnly? NextBillingDate { get; set; }
    public DateOnly PurchaseDate { get; set; }
    public int? CustomIntervalDays { get; set; }
    public CustomIntervalUnit? CustomIntervalUnit { get; set; }
    public bool IsAutoPay { get; set; }
    public long? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
    public long? HouseholdId { get; set; }
    public string? HouseholdName { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public bool IsOverdue { get; set; }
    public bool IsUpcoming { get; set; }
    public long DaysUntilDue { get; set; }
    public bool IsRenewedToday { get; set; }
    public string Currency { get; set; } = "₹";
}