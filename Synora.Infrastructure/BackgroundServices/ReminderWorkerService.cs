using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Synora.Infrastructure.BackgroundServices;

public sealed class ReminderWorkerService(
    IServiceScopeFactory scopeFactory,
    IOptions<ReminderWorkerOptions> options,
    ILogger<ReminderWorkerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.WorkerEnabled)
        {
            logger.LogInformation("Reminder background worker is disabled (Reminders:WorkerEnabled = false).");
            return;
        }

        var intervalSeconds = Math.Max(5, settings.PollingIntervalSeconds);
        logger.LogInformation(
            "Reminder background worker started (polling every {IntervalSeconds}s, batch size {BatchSize}).",
            intervalSeconds,
            Math.Clamp(settings.BatchSize, 1, 500));

        await RunIterationSafelyAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunIterationSafelyAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Reminder background worker stopping.");
        }
    }

    private async Task RunIterationSafelyAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<ReminderProcessor>();
            var processed = await processor.ProcessDueRemindersAsync(stoppingToken);

            if (processed > 0)
            {
                logger.LogInformation("Reminder background worker processed {Count} due reminder(s).", processed);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Graceful shutdown.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while processing due reminders.");
        }
    }
}
