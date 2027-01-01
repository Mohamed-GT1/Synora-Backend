using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Attendance;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Attendance;

public sealed class FaceRegistrationService(
    AppDbContext dbContext,
    IFaceRecognitionClient faceRecognitionClient,
    IDateTimeProvider dateTimeProvider) : IFaceRegistrationService
{
    public async Task<FaceRegistrationStatusDto> GetStatusAsync(
        long targetUserId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        if (currentUserRole == UserRole.Student && targetUserId != currentUserId)
        {
            throw new ForbiddenException("Students can only view their own face registration status.");
        }

        if (currentUserRole == UserRole.Professor)
        {
            var teachesStudent = await dbContext.Enrollments.AnyAsync(e =>
                e.StudentId == targetUserId &&
                e.EnrollmentStatus == EnrollmentStatus.Approved &&
                e.Offering.ProfessorId == currentUserId, cancellationToken);

            if (!teachesStudent && targetUserId != currentUserId)
            {
                throw new ForbiddenException("You can only view face registration status for students enrolled in your groups.");
            }
        }

        var userExists = await dbContext.Users.AnyAsync(u => u.UserId == targetUserId, cancellationToken);
        if (!userExists)
        {
            throw new NotFoundException($"User with ID {targetUserId} was not found.");
        }

        var record = await dbContext.FaceRepresentations
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.UserId == targetUserId, cancellationToken);

        var hasRealEmbedding = record is not null && !IsPlaceholderEmbedding(record.FaceEmbeddings);
        return new FaceRegistrationStatusDto(targetUserId, hasRealEmbedding, record?.UpdatedAt);
    }

    public async Task<FaceRegistrationStatusDto> RegisterAsync(
        long userId,
        RegisterFaceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        if (user.AccountStatus != AccountStatus.Active)
        {
            throw new ForbiddenException("Only active accounts can register facial data.");
        }

        var embeddingJson = await faceRecognitionClient.GenerateEmbeddingAsync(userId, request.Payload, cancellationToken);
        ValidateJson(embeddingJson);

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var existing = await dbContext.FaceRepresentations
            .FirstOrDefaultAsync(f => f.UserId == userId, cancellationToken);

        if (existing is null)
        {
            existing = new FaceRepresentation
            {
                UserId = userId,
                FaceEmbeddings = embeddingJson,
                CreatedAt = now,
                UpdatedAt = now
            };
            dbContext.FaceRepresentations.Add(existing);
        }
        else
        {
            existing.FaceEmbeddings = embeddingJson;
            existing.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new FaceRegistrationStatusDto(userId, true, existing.UpdatedAt);
    }

    internal static bool IsPlaceholderEmbedding(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return true;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return false;

            if (doc.RootElement.TryGetProperty("sample", out var sampleProp) &&
                sampleProp.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (doc.RootElement.TryGetProperty("embedding", out var embProp) &&
                embProp.ValueKind == JsonValueKind.Array &&
                embProp.GetArrayLength() == 0)
            {
                return true;
            }

            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }

    private static void ValidateJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new BadRequestException("Face embedding payload cannot be empty.");

        try
        {
            using var _ = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            throw new BadRequestException("Face embedding returned by AI service is not valid JSON.");
        }
    }
}
