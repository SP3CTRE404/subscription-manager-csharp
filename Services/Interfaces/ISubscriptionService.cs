using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Services;

public interface ISubscriptionService
{
    // Mutators (State Changes)
    Task<SubscriptionResponse> CreateSubscriptionAsync(SubscriptionRequest request, long loggedInUserId);
    Task<SubscriptionResponse> UpdateSubscriptionAsync(long subscriptionId, SubscriptionRequest request, long loggedInUserId);
    Task<SubscriptionResponse> ExpireSubscriptionAsync(long subscriptionId, long loggedInUserId);

    Task DeleteSubscriptionAsync(long subscriptionId, long loggedInUserId);

    // Read Operations & Metrics
    Task<decimal> CalculateTotalMonthlyCostForUserAsync(long userId, long loggedInUserId);
    Task<List<SubscriptionResponse>> GetAllSubscriptionsForUserAsync(long userId, long loggedInUserId);
    Task<List<SubscriptionResponse>> GetDueSubscriptionsForUserAsync(long userId, long loggedInUserId);
    Task<List<SubscriptionResponse>> GetExpiredSubscriptionsForUserAsync(long userId, long loggedInUserId);
    Task<List<SubscriptionHistoryResponse>> GetSubscriptionHistoryAsync(long subscriptionId, long loggedInUserId);
    Task<List<SubscriptionHistoryResponse>> GetUserHistoryAsync(long userId, long loggedInUserId);

    Task<SubscriptionResponse> ToggleAutoPayAsync(long subscriptionId, long loggedInUserId);
    Task<SubscriptionResponse> ConfirmManualPaymentAsync(long subscriptionId, long loggedInUserId);

    Task ProcessAutomaticRenewalsAsync();
}