namespace Synora.Application.Interfaces;

/// <summary>
/// Provides current UTC timestamps, including Unspecified-kind UTC values
/// compatible with PostgreSQL "timestamp without time zone" columns.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateTime UnspecifiedUtcNow { get; }
}
