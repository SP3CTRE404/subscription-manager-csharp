using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection.Metadata;

namespace SubscriptionManager.Api.models;

[Table("subscriptions")]
public class Subscription
{
    [Required]
    [Key]
    public long Id { get; private set; }

    [Required]
    [Column("service_name")]
    public required string ServiceName { get; set; }

    [Required]
    [Column("amount", TypeName = "decimal(7,2)")]
    public decimal Amount { get; set; }

    [Required]
    [Column("billing_cycle")]
    public BillingCycle BillingCycle { get; set; }
    
    // Only used if billingCycle == CUSTOM
    [Column("custom_interval_days")]
    public int? CustomIntervalDays  { get; set; }
    
    [Required]
    [Column("custom_interval_unit")]
    public CustomIntervalUnit CustomIntervalUnit { get; set; }
    
    [Column("next_billing_date")]
    public DateOnly? NextBillingDate { get; set; }
    
    [Required]
    [Column("purchase_date")]
    public required DateOnly PurchaseDate { get; set; }

    [Required]
    [Column("is_auto_pay")]
    public bool IsAutoPay { get; set; }

    [Required] 
    [Column("status")]
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    
    [StringLength(3)]
    [Column("currency")]
    public string? Currency { get; set; }
    
    public long? UserId { get; set; }

    [ForeignKey("UserId")]
    public User? User { get; set; }
}