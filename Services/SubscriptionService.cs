using SubscriptionManager.Api.Repositories;
using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly UserRepository _userRepo;
    private readonly SubscriptionRepository _subscriptionRepo;
    private readonly SubscriptionHistoryRepository _historyRepo;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(
        SubscriptionRepository subscriptionRepo,
        UserRepository userRepo,
        SubscriptionHistoryRepository historyRepo,
        ILogger<SubscriptionService> logger
        )
    {
        _userRepo = userRepo;
        _subscriptionRepo = subscriptionRepo;
        _historyRepo = historyRepo;
        _logger = logger;
    }

    public DateOnly CalculateNextDate(DateOnly lastDate, BillingCycle cycle, int? customVal, CustomIntervalUnit? unit)
    {
        return cycle switch
        {
            BillingCycle.MONTHLY => lastDate.AddMonths(1),
            BillingCycle.QUARTERLY => lastDate.AddMonths(3),
            BillingCycle.YEARLY => lastDate.AddYears(1),
            BillingCycle.CUSTOM => ReevaluateCustomInterval(lastDate, customVal, unit),
            BillingCycle.ONE_TIME => throw new InvalidOperationException("One-time items do not have recurring cycles."),
            _ => throw new ArgumentOutOfRangeException(nameof(cycle))
        };
    }

    private static DateOnly ReevaluateCustomInterval(DateOnly lastDate, int? customVal, CustomIntervalUnit? unit)
    {
        if (!customVal.HasValue)
        {
            throw new ArgumentException("Custom interval value is required for CUSTOM cycle.");
        }

        return unit switch
        {
            CustomIntervalUnit.MONTHS => lastDate.AddMonths(customVal.Value),
            CustomIntervalUnit.YEARS => lastDate.AddYears(customVal.Value),
            _ => lastDate.AddDays(customVal.Value)
        };
    }

    private DateOnly? CalculateInitialNextBillingDate(DateOnly purchaseDate, BillingCycle cycle, int? customVal, CustomIntervalUnit? unit)
    {
        if (cycle == BillingCycle.ONE_TIME) return null;

        var nextDate = CalculateNextDate(purchaseDate, cycle, customVal, unit);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (nextDate >= today) return nextDate;

        while (true)
        {
            var following = CalculateNextDate(nextDate, cycle, customVal, unit);
            if (following >= today) return nextDate;
            nextDate = following;
        }
    }

    public async Task<SubscriptionResponse> CreateSubscriptionAsync(SubscriptionRequest request, long loggedInUserId)
    {
        _logger.LogInformation("Creating subscription: {Service} for user ID: {User}", request.ServiceName, request.UserId);

        if (!request.UserId.HasValue)
        {
            request.UserId = loggedInUserId;
        }
        else
        {
            await VerifyUserAccessAsync(request.UserId.Value, loggedInUserId);
        }

        var owner = await _userRepo.GetByIdAsync(request.UserId.Value);
        if (owner == null)
        {
            throw new KeyNotFoundException("Associated user not found.");
        }

        if (request.BillingCycle == BillingCycle.CUSTOM && (!request.CustomIntervalDays.HasValue || request.CustomIntervalDays <= 0))
        {
            throw new ArgumentException("Custom interval days are required and must be greater than 0 for CUSTOM billing cycle.");
        }

        var initialNextDate = CalculateInitialNextBillingDate(
            request.PurchaseDate,
            request.BillingCycle,
            request.CustomIntervalDays,
            request.CustomIntervalUnit ?? CustomIntervalUnit.DAYS
        );

        SubscriptionStatus initialStatus = SubscriptionStatus.Active;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.BillingCycle == BillingCycle.ONE_TIME && request.PurchaseDate < today)
        {
            initialStatus = SubscriptionStatus.Expired;
        }

        var subscription = new Subscription
        {
            ServiceName = request.ServiceName,
            Amount = request.Amount,
            BillingCycle = request.BillingCycle,
            CustomIntervalDays = request.CustomIntervalDays,
            CustomIntervalUnit = request.CustomIntervalUnit ?? CustomIntervalUnit.DAYS,
            NextBillingDate = initialNextDate,
            PurchaseDate = request.PurchaseDate,
            Status = initialStatus,
            Currency = request.Currency ?? "₹",
            IsAutoPay = request.IsAutoPay ?? true,
            UserId = owner.Id
        };

        await _subscriptionRepo.AddAsync(subscription);
        await _subscriptionRepo.SaveChangesAsync();

        return ConvertToResponse(subscription);
    }

    private SubscriptionResponse ConvertToResponse(Subscription sub)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        long days = sub.NextBillingDate.HasValue
            ? sub.NextBillingDate.Value.DayNumber - today.DayNumber
            : 0;

        bool isManual = sub.IsAutoPay == false;
        bool upcomingManual = isManual && (days >= 0 && days <= 3);
        bool upcomingAuto = !isManual && (days == 1);
        bool isUpcoming = upcomingManual || upcomingAuto;
        bool isOverdue = isManual && days < 0;
        bool isRenewedToday = !isManual && days == 0;

        SubscriptionStatus finalEnumStatus = isRenewedToday ? SubscriptionStatus.RenewedToday : sub.Status;
        string finalStringStatus = finalEnumStatus switch
        {
            SubscriptionStatus.Active => "ACTIVE",
            SubscriptionStatus.Expired => "EXPIRED",
            SubscriptionStatus.RenewedToday => "RENEWED_TODAY",
            _ => "ACTIVE"
        };

        return new SubscriptionResponse
        {
            Id = sub.Id,
            ServiceName = sub.ServiceName,
            Amount = sub.Amount,
            BillingCycle = sub.BillingCycle,
            NextBillingDate = sub.NextBillingDate,
            PurchaseDate = sub.PurchaseDate,
            CustomIntervalDays = sub.CustomIntervalDays,
            CustomIntervalUnit = sub.CustomIntervalUnit,
            IsAutoPay = sub.IsAutoPay,

            OwnerId = sub.UserId,
            OwnerName = sub.User?.FullName,
            OwnerEmail = sub.User?.Email,

            HouseholdId = sub.User?.HouseholdId,
            HouseholdName = sub.User?.Household?.Name,

            Status = finalStringStatus,
            IsOverdue = isOverdue,
            IsUpcoming = isUpcoming,
            DaysUntilDue = days,
            IsRenewedToday = isRenewedToday,
            Currency = sub.Currency ?? "₹"
        };
    }

    private async Task VerifyUserAccessAsync(long userId, long loggedInUserId)
    {
        if (userId == loggedInUserId)
        {
            return;
        }

        var loggedInUser = await _userRepo.GetByIdAsync(loggedInUserId);
        if (loggedInUser == null)
        {
            throw new KeyNotFoundException("Logged in user not found.");
        }

        var targetUser = await _userRepo.GetByIdAsync(userId);
        if (targetUser == null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        if (loggedInUser.HouseholdId == null ||
            loggedInUser.HouseholdId != targetUser.HouseholdId ||
            !loggedInUser.IsHouseholdAdmin)
        {
            throw new UnauthorizedAccessException("Access Denied: You cannot view this user's data.");
        }
    }

    public async Task<decimal> CalculateTotalMonthlyCostForUserAsync(long userId, long loggedInUserId)
    {
        await VerifyUserAccessAsync(userId, loggedInUserId);

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var personalSubs = await _subscriptionRepo.GetByUserIdAsync(userId);

        return personalSubs
            .Where(sub => sub.Status == SubscriptionStatus.Active)
            .Select(CalculateMonthlyEquivalent)
            .Sum();
    }

    public async Task<List<SubscriptionResponse>> GetAllSubscriptionsForUserAsync(long userId, long loggedInUserId)
    {
        await VerifyUserAccessAsync(userId, loggedInUserId);

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var subs = await _subscriptionRepo.GetByUserIdAsync(userId);

        return subs
            .Where(sub => sub.Status == SubscriptionStatus.Active)
            .Select(ConvertToResponse)
            .ToList();
    }

    public async Task<List<SubscriptionResponse>> GetDueSubscriptionsForUserAsync(long userId, long loggedInUserId)
    {
        await VerifyUserAccessAsync(userId, loggedInUserId);

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var subs = await _subscriptionRepo.GetByUserIdAsync(userId);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return subs
            .Where(sub => sub.Status == SubscriptionStatus.Active &&
                          sub.NextBillingDate.HasValue &&
                          sub.NextBillingDate.Value <= today &&
                          sub.IsAutoPay == false)
            .Select(ConvertToResponse)
            .ToList();
    }

    public async Task<List<SubscriptionResponse>> GetExpiredSubscriptionsForUserAsync(long userId, long loggedInUserId)
    {
        await VerifyUserAccessAsync(userId, loggedInUserId);

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var subs = await _subscriptionRepo.GetByUserIdAsync(userId);

        return subs
            .Where(sub => sub.Status == SubscriptionStatus.Expired)
            .Select(ConvertToResponse)
            .ToList();
    }

    public async Task<List<SubscriptionHistoryResponse>> GetUserHistoryAsync(long userId, long loggedInUserId)
    {
        await VerifyUserAccessAsync(userId, loggedInUserId);

        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) throw new KeyNotFoundException("User not found.");

        var historyLogs = await _historyRepo.GetByUserIdAsync(userId);
        return historyLogs.Select(h => new SubscriptionHistoryResponse
        {
            Id = h.Id,
            SubscriptionId = h.SubscriptionId,
            SubscriptionName = h.ServiceName,
            AmountPaid = h.Amount,
            PaymentDate = h.PaymentDate
        }).ToList();
    }

    public decimal CalculateMonthlyEquivalent(Subscription sub)
    {
        return sub.BillingCycle switch
        {
            BillingCycle.MONTHLY => sub.Amount,
            BillingCycle.QUARTERLY => Math.Round(sub.Amount / 3m, 2, MidpointRounding.AwayFromZero),
            BillingCycle.YEARLY => Math.Round(sub.Amount / 12m, 2, MidpointRounding.AwayFromZero),
            BillingCycle.ONE_TIME => sub.Amount,
            BillingCycle.CUSTOM => EvaluateCustomMonthlyBurn(sub),
            _ => 0m
        };
    }

    private static decimal EvaluateCustomMonthlyBurn(Subscription sub)
    {
        if (!sub.CustomIntervalDays.HasValue || sub.CustomIntervalDays <= 0) return sub.Amount;

        var unit = sub.CustomIntervalUnit;
        return unit switch
        {
            CustomIntervalUnit.MONTHS => Math.Round(sub.Amount / sub.CustomIntervalDays.Value, 2, MidpointRounding.AwayFromZero),
            CustomIntervalUnit.YEARS => Math.Round(sub.Amount / (sub.CustomIntervalDays.Value * 12m), 2, MidpointRounding.AwayFromZero),
            _ => Math.Round(sub.Amount / sub.CustomIntervalDays.Value * 30m, 2, MidpointRounding.AwayFromZero)
        };
    }

    private async Task CheckSubscriptionAccessAsync(Subscription sub, long loggedInUserId, string action)
    {
        if (!sub.UserId.HasValue)
        {
            throw new UnauthorizedAccessException($"Access Denied: You cannot {action} this subscription.");
        }

        try
        {
            await VerifyUserAccessAsync(sub.UserId.Value, loggedInUserId);
        }
        catch (UnauthorizedAccessException)
        {
            throw new UnauthorizedAccessException($"Access Denied: You cannot {action} this subscription.");
        }
    }

    public async Task<SubscriptionResponse> UpdateSubscriptionAsync(long subscriptionId, SubscriptionRequest request, long loggedInUserId)
    {
        var sub = await _subscriptionRepo.GetByIdAsync(subscriptionId);
        if (sub == null)
        {
            throw new KeyNotFoundException("Subscription not found.");
        }

        await CheckSubscriptionAccessAsync(sub, loggedInUserId, "modify");

        bool billingParamsChanged = false;
        if (!string.IsNullOrWhiteSpace(request.ServiceName)) sub.ServiceName = request.ServiceName;
        if (request.Amount > 0) sub.Amount = request.Amount;

        if (request.BillingCycle != sub.BillingCycle)
        {
            sub.BillingCycle = request.BillingCycle;
            billingParamsChanged = true;
        }
        if (request.CustomIntervalDays != sub.CustomIntervalDays)
        {
            sub.CustomIntervalDays = request.CustomIntervalDays;
            billingParamsChanged = true;
        }
        if (request.CustomIntervalUnit != sub.CustomIntervalUnit)
        {
            sub.CustomIntervalUnit = request.CustomIntervalUnit ?? CustomIntervalUnit.DAYS;
            billingParamsChanged = true;
        }
        if (request.PurchaseDate != sub.PurchaseDate)
        {
            sub.PurchaseDate = request.PurchaseDate;
            billingParamsChanged = true;
        }

        if (request.IsAutoPay.HasValue) sub.IsAutoPay = request.IsAutoPay.Value;
        if (!string.IsNullOrWhiteSpace(request.Currency)) sub.Currency = request.Currency;

        if (request.NextBillingDate == null)
        {
            if (billingParamsChanged)
            {
                sub.NextBillingDate = CalculateInitialNextBillingDate(
                    sub.PurchaseDate,
                    sub.BillingCycle,
                    sub.CustomIntervalDays,
                    sub.CustomIntervalUnit
                );
            }
        }
        else
        {
            sub.NextBillingDate = request.NextBillingDate;
        }

        if (sub.BillingCycle == BillingCycle.CUSTOM && (!sub.CustomIntervalDays.HasValue || sub.CustomIntervalDays <= 0))
        {
            throw new ArgumentException("Custom interval days are required and must be greater than 0 for CUSTOM billing cycle.");
        }

        await _subscriptionRepo.SaveChangesAsync();
        return ConvertToResponse(sub);
    }

    public async Task<SubscriptionResponse> ExpireSubscriptionAsync(long subscriptionId, long loggedInUserId)
    {
        var subscription = await _subscriptionRepo.GetByIdAsync(subscriptionId);
        if (subscription == null) throw new KeyNotFoundException("Subscription not found.");

        await CheckSubscriptionAccessAsync(subscription, loggedInUserId, "expire");

        subscription.Status = SubscriptionStatus.Expired;

        await _subscriptionRepo.UpdateAsync(subscription);

        return ConvertToResponse(subscription);
    }


    public async Task DeleteSubscriptionAsync(long subscriptionId, long loggedInUserId)
    {
        var sub = await _subscriptionRepo.GetByIdAsync(subscriptionId);
        if (sub == null)
        {
            throw new KeyNotFoundException("Subscription not found.");
        }

        await CheckSubscriptionAccessAsync(sub, loggedInUserId, "delete");

        await _historyRepo.DeleteBySubscriptionIdAsync(subscriptionId);

        _subscriptionRepo.Delete(sub);
        await _subscriptionRepo.SaveChangesAsync();
    }

    public async Task<List<SubscriptionHistoryResponse>> GetSubscriptionHistoryAsync(long subscriptionId, long loggedInUserId)
    {
        var subscription = await _subscriptionRepo.GetByIdAsync(subscriptionId);
        if (subscription == null)
        {
            throw new KeyNotFoundException($"Subscription with ID {subscriptionId} was not found.");
        }

        await CheckSubscriptionAccessAsync(subscription, loggedInUserId, "view history for");

        var historyLogs = await _historyRepo.GetBySubscriptionIdAsync(subscriptionId);

        return historyLogs.Select(h => new SubscriptionHistoryResponse
        {
            Id = h.Id,
            SubscriptionId = h.SubscriptionId,
            SubscriptionName = h.ServiceName,
            AmountPaid = h.Amount,
            PaymentDate = h.PaymentDate
        }).ToList();
    }

    public async Task<SubscriptionResponse> ToggleAutoPayAsync(long subscriptionId, long loggedInUserId)
    {
        var subscription = await _subscriptionRepo.GetByIdAsync(subscriptionId);
        if (subscription == null) throw new KeyNotFoundException("Subscription not found.");
        await CheckSubscriptionAccessAsync(subscription, loggedInUserId, "modify");

        subscription.IsAutoPay = !subscription.IsAutoPay;

        await _subscriptionRepo.UpdateAsync(subscription);
        return ConvertToResponse(subscription);
    }

    public async Task<SubscriptionResponse> ConfirmManualPaymentAsync(long subscriptionId, long loggedInUserId)
    {
        var subscription = await _subscriptionRepo.GetByIdAsync(subscriptionId);
        if (subscription == null) throw new KeyNotFoundException("Subscription not found.");
        await CheckSubscriptionAccessAsync(subscription, loggedInUserId, "modify");

        var historyLog = new SubscriptionHistory
        {
            SubscriptionId = subscription.Id,
            Amount = subscription.Amount, 
            PaymentDate = DateOnly.FromDateTime(DateTime.UtcNow),
        };
        await _historyRepo.AddAsync(historyLog); 

        subscription.NextBillingDate = CalculateNextBillingDate(
            subscription.NextBillingDate, 
            subscription.BillingCycle, 
            subscription.CustomIntervalDays, // Matched your exact model property
            subscription.CustomIntervalUnit
        );
        
        if (subscription.Status == SubscriptionStatus.Expired)
        {
            subscription.Status = SubscriptionStatus.Active;
        }

        await _subscriptionRepo.UpdateAsync(subscription);
        return ConvertToResponse(subscription);
    }

    private DateOnly? CalculateNextBillingDate(DateOnly? currentDate, BillingCycle cycle, int? customIntervalDays, CustomIntervalUnit customUnit)
    {
        if (!currentDate.HasValue) return null;

        return cycle switch
        {
            BillingCycle.MONTHLY => currentDate.Value.AddMonths(1),
            BillingCycle.QUARTERLY => currentDate.Value.AddMonths(3),
            BillingCycle.YEARLY => currentDate.Value.AddYears(1),
            
            BillingCycle.CUSTOM => customUnit switch
            {
                CustomIntervalUnit.DAYS => currentDate.Value.AddDays(customIntervalDays ?? 1),
                CustomIntervalUnit.MONTHS => currentDate.Value.AddMonths(customIntervalDays ?? 1),
                CustomIntervalUnit.YEARS => currentDate.Value.AddYears(customIntervalDays ?? 1),
                _ => currentDate.Value.AddMonths(1) 
            },
            
            BillingCycle.ONE_TIME => currentDate.Value, 
            
            _ => currentDate.Value.AddMonths(1)
        };
    }

    public async Task ProcessAutomaticRenewalsAsync()
    {
        _logger.LogInformation("Starting automatic renewal process for expired subscriptions.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var allActive = await _subscriptionRepo.GetAllActiveAsync();

        var oneTimeToExpire = allActive
            .Where(s => s.BillingCycle == BillingCycle.ONE_TIME && s.PurchaseDate < today)
            .ToList();

        foreach (var sub in oneTimeToExpire)
        {
            sub.Status = SubscriptionStatus.Expired;
            await _subscriptionRepo.UpdateAsync(sub);
            _logger.LogInformation($"Expired ONE_TIME subscription '{sub.ServiceName}' (ID: {sub.Id}).");
        }

        var expiredSubscriptions = allActive
            .Where(s => s.BillingCycle != BillingCycle.ONE_TIME && s.NextBillingDate.HasValue && s.NextBillingDate.Value < today)
            .ToList();

        int renewalCount = 0;
        foreach (var sub in expiredSubscriptions)
        {
            if (!sub.IsAutoPay) continue;

            var historyDate = sub.NextBillingDate!.Value;
            var newDate = CalculateNextBillingDate(historyDate, sub.BillingCycle, sub.CustomIntervalDays, sub.CustomIntervalUnit);

            await RecordHistoryAsync(sub, historyDate);

            while (newDate.HasValue && newDate.Value < today)
            {
                historyDate = newDate.Value;
                newDate = CalculateNextBillingDate(newDate.Value, sub.BillingCycle, sub.CustomIntervalDays, sub.CustomIntervalUnit);
                await RecordHistoryAsync(sub, historyDate);
            }

            sub.NextBillingDate = newDate;
            await _subscriptionRepo.UpdateAsync(sub);

            _logger.LogInformation($"Renewed subscription '{sub.ServiceName}' (ID: {sub.Id}). New billing date is {newDate}.");
            renewalCount++;
        }

        _logger.LogInformation($"Finished automatic renewal process. Renewed {renewalCount} subscriptions.");
    }

    private async Task RecordHistoryAsync(Subscription sub, DateOnly paymentDate)
    {
        var history = new SubscriptionHistory
        {
            SubscriptionId = sub.Id,
            Amount = sub.Amount,
            PaymentDate = paymentDate,
            Currency = sub.Currency
        };
        await _historyRepo.AddAsync(history);
    }
}