using SubscriptionManager.Api.Services;

namespace SubscriptionManager.Api.Workers;

public class DailyAutomationWorker(IServiceScopeFactory scopeFactory, ILogger<DailyAutomationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Daily Automation Worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            var nextRun = now.Date.AddDays(1).AddHours(1);
            if (now.Hour < 1) nextRun = now.Date.AddHours(1);

            var timeToWait = nextRun - now;
            logger.LogInformation($"Worker sleeping for {timeToWait.TotalHours:F2} hours.");

            await Task.Delay(timeToWait, stoppingToken);

            try
            {
                logger.LogInformation("Waking up to process daily subscription rules...");

                using var scope = scopeFactory.CreateScope();

                var subscriptionService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();
                var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

                await subscriptionService.ProcessAutomaticRenewalsAsync();
                await notificationService.CheckAndSendNotificationsAsync();

                logger.LogInformation("Daily processing completed successfully.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred during daily background processing.");
            }
        }
    }
}
