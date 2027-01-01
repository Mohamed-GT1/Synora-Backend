using System.Reflection;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.AI;

namespace Synora.Tests.UnitTests;

public class AttendanceRulesTests
{
    private static readonly Type HelperType = typeof(Synora.Infrastructure.DependencyInjection).Assembly
        .GetType("Synora.Infrastructure.Attendance.AttendanceHelpers", throwOnError: true)!;

    private static readonly Type FaceServiceType = typeof(Synora.Infrastructure.DependencyInjection).Assembly
        .GetType("Synora.Infrastructure.Attendance.FaceRegistrationService", throwOnError: true)!;

    private static AttendanceStatus Evaluate(DateTime start, DateTime checkIn, int? offeringThreshold, int defaultThreshold)
    {
        var method = HelperType.GetMethod("EvaluateCheckInStatus", BindingFlags.Public | BindingFlags.Static)!;
        return (AttendanceStatus)method.Invoke(null, [start, checkIn, offeringThreshold, defaultThreshold])!;
    }

    [Fact]
    public void EvaluateCheckInStatus_RespectsOfferingThresholdAndFallback()
    {
        var start = new DateTime(2027, 2, 1, 9, 0, 0);

        // Offering threshold = 15 min
        Assert.Equal(AttendanceStatus.Present, Evaluate(start, start.AddMinutes(10), 15, 20));
        Assert.Equal(AttendanceStatus.Present, Evaluate(start, start.AddMinutes(15), 15, 20));
        Assert.Equal(AttendanceStatus.Late, Evaluate(start, start.AddMinutes(15).AddSeconds(1), 15, 20));

        // Null offering threshold falls back to default (20 min)
        Assert.Equal(AttendanceStatus.Present, Evaluate(start, start.AddMinutes(18), null, 20));
        Assert.Equal(AttendanceStatus.Late, Evaluate(start, start.AddMinutes(21), null, 20));

        // Zero threshold = strict on-time policy
        Assert.Equal(AttendanceStatus.Present, Evaluate(start, start, 0, 15));
        Assert.Equal(AttendanceStatus.Late, Evaluate(start, start.AddSeconds(1), 0, 15));
    }

    [Fact]
    public void ComputeStatistics_CalculatesCountsAndPercentages()
    {
        var method = HelperType.GetMethod("ComputeStatistics", BindingFlags.Public | BindingFlags.Static)!;
        var records = new List<AttendanceRecord>
        {
            new() { AttendanceStatus = AttendanceStatus.Present, PresencePercentage = 100m },
            new() { AttendanceStatus = AttendanceStatus.Late, PresencePercentage = 90m },
            new() { AttendanceStatus = AttendanceStatus.Excused, PresencePercentage = null },
            new() { AttendanceStatus = AttendanceStatus.Absent, PresencePercentage = 0m }
        };

        var stats = (Synora.Application.DTOs.Attendance.AttendanceStatisticsDto)method.Invoke(null, [records])!;

        Assert.Equal(4, stats.TotalRecords);
        Assert.Equal(1, stats.PresentCount);
        Assert.Equal(1, stats.LateCount);
        Assert.Equal(1, stats.AbsentCount);
        Assert.Equal(1, stats.ExcusedCount);
        Assert.Equal(75.00m, stats.AttendancePercentage);
        Assert.Equal(63.33m, stats.AveragePresencePercentage);
    }

    [Fact]
    public void IsPlaceholderEmbedding_DetectsPlaceholderVsRealJson()
    {
        var method = FaceServiceType.GetMethod("IsPlaceholderEmbedding", BindingFlags.NonPublic | BindingFlags.Static)!;
        bool IsPlaceholder(string json) => (bool)method.Invoke(null, [json])!;

        Assert.True(IsPlaceholder("{\"sample\": true, \"embedding\": []}"));
        Assert.True(IsPlaceholder("{\"embedding\": []}"));
        Assert.True(IsPlaceholder(""));
        Assert.False(IsPlaceholder("{\"embedding\": [0.12, -0.34, 0.56]}"));
    }

    [Fact]
    public async Task NotConfiguredFaceRecognitionClient_Throws501Exception()
    {
        var client = new NotConfiguredFaceRecognitionClient();

        var ex1 = await Assert.ThrowsAsync<FeatureNotConfiguredException>(
            () => client.GenerateEmbeddingAsync(4, null));
        Assert.Equal(501, ex1.StatusCode);

        var ex2 = await Assert.ThrowsAsync<FeatureNotConfiguredException>(
            () => client.VerifyAsync(4, "{}", null));
        Assert.Equal(501, ex2.StatusCode);
    }
}
