namespace Synora.Infrastructure.Attendance;

public sealed class AttendanceOptions
{
    public const string SectionName = "Attendance";

    /// <summary>
    /// Fallback lateness cutoff (minutes after session start) when a course offering
    /// has late_threshold_minutes = NULL.
    /// </summary>
    public int DefaultLateThresholdMinutes { get; set; } = 15;

    /// <summary>
    /// Optional default presence percentage recorded when status is Late via face check-in.
    /// Leave null when no universal policy is configured.
    /// </summary>
    public decimal? DefaultLatePresencePercentage { get; set; }
}
