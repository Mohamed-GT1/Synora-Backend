using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;

namespace Synora.Infrastructure.AI;

/// <summary>
/// Safe default implementation until the external AI developer supplies the facial-recognition contract.
/// </summary>
public sealed class NotConfiguredFaceRecognitionClient : IFaceRecognitionClient
{
    private const string Message =
        "External AI facial-recognition service contract has not been configured yet.";

    public Task<string> GenerateEmbeddingAsync(
        long userId,
        string? inputPayload,
        CancellationToken cancellationToken = default)
    {
        throw new FeatureNotConfiguredException(Message);
    }

    public Task<FaceVerificationResult> VerifyAsync(
        long userId,
        string storedEmbeddingJson,
        string? inputPayload,
        CancellationToken cancellationToken = default)
    {
        throw new FeatureNotConfiguredException(Message);
    }
}
