namespace SubscriptionManager.Api.DTO;

public class SubscriptionHistoryResponse
{
    public long Id { get; set; }
    public long SubscriptionId { get; set; }
    public string SubscriptionName { get; set; } = null!;
    public decimal AmountPaid { get; set; }
    public DateOnly PaymentDate { get; set; }
    public string? Notes { get; set; }
}