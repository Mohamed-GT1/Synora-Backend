using Synora.Infrastructure.Time;

namespace Synora.Tests.UnitTests;

public class DateTimeProviderTests
{
    [Fact]
    public void UtcNow_ReturnsUtcKind()
    {
        var provider = new DateTimeProvider();

        var now = provider.UtcNow;

        Assert.Equal(DateTimeKind.Utc, now.Kind);
    }

    [Fact]
    public void UnspecifiedUtcNow_ReturnsUnspecifiedKindCloseToUtcNow()
    {
        var provider = new DateTimeProvider();

        var before = DateTime.UtcNow;
        var value = provider.UnspecifiedUtcNow;
        var after = DateTime.UtcNow;

        Assert.Equal(DateTimeKind.Unspecified, value.Kind);
        Assert.InRange(value, before.AddMilliseconds(-5), after.AddMilliseconds(5));
    }
}
