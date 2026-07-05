using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore; // Needed if you want to use the [Index] attribute right here

namespace SubscriptionManager.Api.models;

[Table("subscription_history")]
[Index(nameof(SubscriptionId), nameof(PaymentDate), Name = "idx_subscription_history_sub_date", IsUnique = false)] // Matches your composite index!
public class SubscriptionHistory
{
    [Key]
    public long Id { get; private set; }

    [Column("subscription_id")]
    public long SubscriptionId { get; set; }
 
    [ForeignKey(nameof(SubscriptionId))]
    [JsonIgnore] 
    public Subscription Subscription { get; set; } = null!;

    [Column("amount", TypeName = "decimal(7,2)")]
    public decimal Amount { get; set; }

    [Column("payment_date")]
    public DateOnly PaymentDate { get; set; }

    [Column("recorded_at")]
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow; 

    [Column("currency")]
    [StringLength(3)]
    public string? Currency { get; set; }

    [JsonPropertyName("serviceName")]
    public string ServiceName => Subscription != null ? Subscription.ServiceName : "Unknown Service";

    [JsonPropertyName("subscriptionId")]
    public long? HistorySubscriptionId => Subscription != null ? Subscription.Id : null;
}