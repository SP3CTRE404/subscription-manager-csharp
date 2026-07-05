using System.Text.Json.Serialization;

namespace SubscriptionManager.Api.models;

public enum BillingCycle
{
    MONTHLY,
    QUARTERLY,
    YEARLY,
    CUSTOM,
    ONE_TIME
}