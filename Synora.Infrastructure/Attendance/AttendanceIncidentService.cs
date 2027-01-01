using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Attendance;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Attendance;

public sealed class AttendanceIncidentService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IAttendanceIncidentService
{
    public async Task<AttendanceIncidentDto> ReportAsync(
        long studentId,
        CreateAttendanceIncidentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.IncidentType))
            throw new BadRequestException("Invalid incident type.");

        var session = await dbContext.LectureSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SessionId == request.SessionId, cancellationToken)
            ?? throw new NotFoundException($"Lecture session with ID {request.SessionId} was not found.");

        var isEnrolled = await dbContext.Enrollments.AnyAsync(e =>
            e.OfferingId == session.OfferingId &&
            e.StudentId == studentId &&
            e.EnrollmentStatus == EnrollmentStatus.Approved, cancellationToken);

        if (!isEnrolled)
            throw new ForbiddenException("You can only report attendance incidents for courses you are enrolled in.");

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var incident = new AttendanceIncident
        {
            SessionId = request.SessionId,
            StudentId = studentId,
            IncidentType = request.IncidentType,
            Description = request.Description?.Trim(),
            Status = AttendanceIncidentStatus.Open,
            ReportedAt = now
        };

        // Reporting an incident MUST NOT modify attendance records.
        dbContext.AttendanceIncidents.Add(incident);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(incident.AttendanceAccidentId, cancellationToken);
    }

    public async Task<PagedResultDto<AttendanceIncidentDto>> GetMyIncidentsAsync(
        long studentId,
        AttendanceIncidentQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseQuery().Where(i => i.StudentId == studentId);
        return await ExecutePagedQueryAsync(q, query, cancellationToken);
    }

    public async Task<PagedResultDto<AttendanceIncidentDto>> GetPagedAsync(
        AttendanceIncidentQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var q = BaseQuery();

        if (currentUserRole == UserRole.Professor)
        {
            q = q.Where(i => i.Session.Offering.ProfessorId == currentUserId);
        }

        return await ExecutePagedQueryAsync(q, query, cancellationToken);
    }

    public async Task<AttendanceIncidentDto> GetByIdAsync(
        long incidentId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var incident = await BaseQuery()
            .FirstOrDefaultAsync(i => i.AttendanceAccidentId == incidentId, cancellationToken)
            ?? throw new NotFoundException($"Attendance incident with ID {incidentId} was not found.");

        if (currentUserRole == UserRole.Student && incident.StudentId != currentUserId)
            throw new ForbiddenException("You can only view your own attendance incidents.");

        if (currentUserRole == UserRole.Professor && incident.Session.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        return AttendanceHelpers.ToDto(incident);
    }

    public async Task<AttendanceIncidentDto> MarkUnderReviewAsync(
        long incidentId,
        long reviewerId,
        UserRole reviewerRole,
        CancellationToken cancellationToken = default)
    {
        var incident = await dbContext.AttendanceIncidents
            .Include(i => i.Session).ThenInclude(s => s.Offering)
            .FirstOrDefaultAsync(i => i.AttendanceAccidentId == incidentId, cancellationToken)
            ?? throw new NotFoundException($"Attendance incident with ID {incidentId} was not found.");

        EnsureCanReview(incident, reviewerId, reviewerRole);

        if (incident.Status != AttendanceIncidentStatus.Open)
        {
            throw new ConflictException($"Only Open incidents can be marked UnderReview. Current status: {incident.Status}.");
        }

        incident.Status = AttendanceIncidentStatus.UnderReview;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(incident.AttendanceAccidentId, cancellationToken);
    }

    public async Task<AttendanceIncidentDto> ResolveAsync(
        long incidentId,
        ResolveAttendanceIncidentRequestDto request,
        long reviewerId,
        UserRole reviewerRole,
        CancellationToken cancellationToken = default)
    {
        var incident = await dbContext.AttendanceIncidents
            .Include(i => i.Session).ThenInclude(s => s.Offering)
            .FirstOrDefaultAsync(i => i.AttendanceAccidentId == incidentId, cancellationToken)
            ?? throw new NotFoundException($"Attendance incident with ID {incidentId} was not found.");

        EnsureCanReview(incident, reviewerId, reviewerRole);

        if (incident.Status is not (AttendanceIncidentStatus.Open or AttendanceIncidentStatus.UnderReview))
        {
            throw new ConflictException($"Only Open or UnderReview incidents can be resolved. Current status: {incident.Status}.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        incident.Status = AttendanceIncidentStatus.Resolved;
        incident.ResolvedBy = reviewerId;
        incident.ResolvedAt = now < incident.ReportedAt ? incident.ReportedAt : now;
        incident.ResolutionNotes = request.ResolutionNotes?.Trim();

        // Only modify attendance when explicitly requested by the authorized reviewer.
        if (request.AttendanceCorrection is not null)
        {
            var corr = request.AttendanceCorrection;
            if (!Enum.IsDefined(corr.AttendanceStatus))
                throw new BadRequestException("Invalid attendance status in correction.");

            if (string.IsNullOrWhiteSpace(corr.ModificationReason))
                throw new BadRequestException("ModificationReason is required when correcting attendance.");

            var existingRecord = await dbContext.AttendanceRecords
                .FirstOrDefaultAsync(r =>
                    r.SessionId == incident.SessionId && r.StudentId == incident.StudentId, cancellationToken);

            if (existingRecord is null)
            {
                dbContext.AttendanceRecords.Add(new AttendanceRecord
                {
                    SessionId = incident.SessionId,
                    StudentId = incident.StudentId,
                    ManuallyModifiedByUserId = reviewerId,
                    AttendanceStatus = corr.AttendanceStatus,
                    VerificationMethod = VerificationMethod.Manual,
                    CheckInTime = corr.CheckInTime.HasValue
                        ? DateTime.SpecifyKind(corr.CheckInTime.Value, DateTimeKind.Unspecified)
                        : null,
                    PresencePercentage = corr.PresencePercentage,
                    ModificationReason = corr.ModificationReason.Trim(),
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
            else
            {
                existingRecord.AttendanceStatus = corr.AttendanceStatus;
                existingRecord.VerificationMethod = VerificationMethod.Manual;
                existingRecord.ManuallyModifiedByUserId = reviewerId;
                existingRecord.ModificationReason = corr.ModificationReason.Trim();
                existingRecord.PresencePercentage = corr.PresencePercentage;
                if (corr.CheckInTime.HasValue)
                {
                    existingRecord.CheckInTime = DateTime.SpecifyKind(corr.CheckInTime.Value, DateTimeKind.Unspecified);
                }
                existingRecord.UpdatedAt = now;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await LoadDtoAsync(incident.AttendanceAccidentId, cancellationToken);
    }

    public async Task<AttendanceIncidentDto> RejectAsync(
        long incidentId,
        ReviewAttendanceIncidentRequestDto request,
        long reviewerId,
        UserRole reviewerRole,
        CancellationToken cancellationToken = default)
    {
        var incident = await dbContext.AttendanceIncidents
            .Include(i => i.Session).ThenInclude(s => s.Offering)
            .FirstOrDefaultAsync(i => i.AttendanceAccidentId == incidentId, cancellationToken)
            ?? throw new NotFoundException($"Attendance incident with ID {incidentId} was not found.");

        EnsureCanReview(incident, reviewerId, reviewerRole);

        if (incident.Status is not (AttendanceIncidentStatus.Open or AttendanceIncidentStatus.UnderReview))
        {
            throw new ConflictException($"Only Open or UnderReview incidents can be rejected. Current status: {incident.Status}.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        incident.Status = AttendanceIncidentStatus.Rejected;
        incident.ResolvedBy = reviewerId;
        incident.ResolvedAt = now < incident.ReportedAt ? incident.ReportedAt : now;
        incident.ResolutionNotes = request.ResolutionNotes?.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadDtoAsync(incident.AttendanceAccidentId, cancellationToken);
    }

    private static void EnsureCanReview(AttendanceIncident incident, long reviewerId, UserRole reviewerRole)
    {
        if (reviewerRole == UserRole.Professor && incident.Session.Offering.ProfessorId != reviewerId)
        {
            throw new ForbiddenException("You are not assigned to this course group.");
        }
    }

    private static async Task<PagedResultDto<AttendanceIncidentDto>> ExecutePagedQueryAsync(
        IQueryable<AttendanceIncident> q,
        AttendanceIncidentQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (query.OfferingId.HasValue)
            q = q.Where(i => i.Session.OfferingId == query.OfferingId.Value);
        if (query.SessionId.HasValue)
            q = q.Where(i => i.SessionId == query.SessionId.Value);
        if (query.Status.HasValue)
            q = q.Where(i => i.Status == query.Status.Value);
        if (query.IncidentType.HasValue)
            q = q.Where(i => i.IncidentType == query.IncidentType.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(i => i.ReportedAt)
            .ThenByDescending(i => i.AttendanceAccidentId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AttendanceIncidentDto>(
            items.Select(AttendanceHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    private IQueryable<AttendanceIncident> BaseQuery() =>
        dbContext.AttendanceIncidents
            .AsNoTracking()
            .Include(i => i.Student)
            .Include(i => i.Resolver)
            .Include(i => i.Session).ThenInclude(s => s.Offering).ThenInclude(o => o.Course);

    private async Task<AttendanceIncidentDto> LoadDtoAsync(long incidentId, CancellationToken cancellationToken)
    {
        var loaded = await BaseQuery()
            .FirstAsync(i => i.AttendanceAccidentId == incidentId, cancellationToken);
        return AttendanceHelpers.ToDto(loaded);
    }
}
