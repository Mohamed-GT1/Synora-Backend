using System.Reflection;
using Synora.Domain.Enums;

namespace Synora.Tests.UnitTests;

public class AcademicRulesTests
{
    [Fact]
    public void SystemDayOfWeek_MapsCorrectlyToSpecDayOfWeekValue()
    {
        Assert.Equal(DayOfWeekValue.Sunday, (DayOfWeekValue)((int)DayOfWeek.Sunday + 1));
        Assert.Equal(DayOfWeekValue.Monday, (DayOfWeekValue)((int)DayOfWeek.Monday + 1));
        Assert.Equal(DayOfWeekValue.Tuesday, (DayOfWeekValue)((int)DayOfWeek.Tuesday + 1));
        Assert.Equal(DayOfWeekValue.Wednesday, (DayOfWeekValue)((int)DayOfWeek.Wednesday + 1));
        Assert.Equal(DayOfWeekValue.Thursday, (DayOfWeekValue)((int)DayOfWeek.Thursday + 1));
        Assert.Equal(DayOfWeekValue.Friday, (DayOfWeekValue)((int)DayOfWeek.Friday + 1));
        Assert.Equal(DayOfWeekValue.Saturday, (DayOfWeekValue)((int)DayOfWeek.Saturday + 1));
    }

    [Fact]
    public void AcademicHelpers_DateRangesOverlap_DetectsOverlapCorrectly()
    {
        var helperType = typeof(Synora.Infrastructure.DependencyInjection).Assembly
            .GetType("Synora.Infrastructure.Academic.AcademicHelpers", throwOnError: true)!;
        var method = helperType.GetMethod("DateRangesOverlap", BindingFlags.Public | BindingFlags.Static)!;

        bool Overlap(DateOnly? a1, DateOnly? a2, DateOnly? b1, DateOnly? b2) =>
            (bool)method.Invoke(null, [a1, a2, b1, b2])!;

        Assert.True(Overlap(new(2026, 9, 1), new(2026, 12, 31), new(2026, 12, 1), new(2027, 1, 15)));
        Assert.False(Overlap(new(2026, 9, 1), new(2026, 11, 30), new(2026, 12, 1), new(2027, 1, 15)));
        Assert.True(Overlap(null, null, new(2026, 9, 1), new(2026, 12, 31)));
    }
}
