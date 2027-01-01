namespace Synora.Application.Interfaces;

/// <summary>
/// Abstraction for the external AI facial-recognition component.
/// No concrete HTTP contract or confidence threshold is assumed until the AI team provides it.
/// </summary>
public interface IFaceRecognitionClient
{
    /// <summary>
    /// Generates a JSONB-compatible facial embedding representation for the specified user.
    /// </summary>
    Task<string> GenerateEmbeddingAsync(
        long userId,
        string? inputPayload,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies a check-in payload against the stored facial embedding representation.
    /// </summary>
    Task<FaceVerificationResult> VerifyAsync(
        long userId,
        string storedEmbeddingJson,
        string? inputPayload,
        CancellationToken cancellationToken = default);
}

public sealed record FaceVerificationResult(bool IsMatch);
