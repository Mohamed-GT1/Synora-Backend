namespace Synora.Infrastructure.BackgroundServices;

public sealed class ReminderWorkerOptions
{
    public const string SectionName = "Reminders";

    public bool WorkerEnabled { get; set; } = true;
    public int PollingIntervalSeconds { get; set; } = 30;
    public int BatchSize { get; set; } = 50;
}
