using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Academic;

public sealed class EnrollmentService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IEnrollmentService
{
    public async Task<EnrollmentDto> RequestEnrollmentAsync(
        long studentId,
        CreateEnrollmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var offering = await dbContext.CourseOfferings.AsNoTracking()
            .FirstOrDefaultAsync(o => o.OfferingId == request.OfferingId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {request.OfferingId} was not found.");

        if (offering.OfferingStatus is not (OfferingStatus.Upcoming or OfferingStatus.Active))
        {
            throw new BadRequestException($"Cannot request enrollment for an offering with status '{offering.OfferingStatus}'.");
        }

        var exists = await dbContext.Enrollments
            .AnyAsync(e => e.StudentId == studentId && e.OfferingId == request.OfferingId, cancellationToken);
        if (exists)
        {
            throw new ConflictException("You already have an enrollment record for this course group.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var enrollment = new Enrollment
        {
            StudentId = studentId,
            OfferingId = request.OfferingId,
            EnrollmentStatus = EnrollmentStatus.Pending,
            RequestedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Enrollments.Add(enrollment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(enrollment.EnrollmentId, cancellationToken);
    }

    public Task<PagedResultDto<EnrollmentDto>> GetMyEnrollmentsAsync(
        long studentId,
        int page,
        int pageSize,
        EnrollmentStatus? status,
        CancellationToken cancellationToken = default)
    {
        return GetPagedAsync(new EnrollmentQueryParameters
        {
            Page = page,
            PageSize = pageSize,
            StudentId = studentId,
            Status = status
        }, cancellationToken);
    }

    public async Task<EnrollmentDto> WithdrawAsync(
        long enrollmentId,
        long studentId,
        CancellationToken cancellationToken = default)
    {
        var enrollment = await dbContext.Enrollments
            .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId, cancellationToken)
            ?? throw new NotFoundException($"Enrollment with ID {enrollmentId} was not found.");

        if (enrollment.StudentId != studentId)
        {
            throw new ForbiddenException("You can only withdraw your own enrollment.");
        }

        if (enrollment.EnrollmentStatus is not (EnrollmentStatus.Pending or EnrollmentStatus.Approved))
        {
            throw new ConflictException($"Cannot withdraw an enrollment with status '{enrollment.EnrollmentStatus}'.");
        }

        enrollment.EnrollmentStatus = EnrollmentStatus.Withdrawn;
        enrollment.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(enrollment.EnrollmentId, cancellationToken);
    }

    public async Task<PagedResultDto<EnrollmentDto>> GetPagedAsync(
        EnrollmentQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.Enrollments
            .AsNoTracking()
            .Include(e => e.Student)
            .Include(e => e.Reviewer)
            .Include(e => e.Offering).ThenInclude(o => o.Course)
            .AsQueryable();

        if (query.OfferingId.HasValue)
            q = q.Where(e => e.OfferingId == query.OfferingId.Value);

        if (query.StudentId.HasValue)
            q = q.Where(e => e.StudentId == query.StudentId.Value);

        if (query.Status.HasValue)
            q = q.Where(e => e.EnrollmentStatus == query.Status.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(e => e.RequestedAt)
            .ThenBy(e => e.EnrollmentId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<EnrollmentDto>(
            items.Select(AcademicHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    public async Task<EnrollmentDto> GetByIdAsync(
        long enrollmentId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var enrollment = await dbContext.Enrollments
            .AsNoTracking()
            .Include(e => e.Student)
            .Include(e => e.Reviewer)
            .Include(e => e.Offering).ThenInclude(o => o.Course)
            .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId, cancellationToken)
            ?? throw new NotFoundException($"Enrollment with ID {enrollmentId} was not found.");

        if (currentUserRole == UserRole.Student && enrollment.StudentId != currentUserId)
            throw new ForbiddenException("You do not have access to this enrollment record.");

        if (currentUserRole == UserRole.Professor && enrollment.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        return AcademicHelpers.ToDto(enrollment);
    }

    public Task<EnrollmentDto> ApproveAsync(
        long enrollmentId,
        long adminUserId,
        CancellationToken cancellationToken = default)
    {
        return ReviewAsync(enrollmentId, adminUserId, EnrollmentStatus.Approved, cancellationToken);
    }

    public Task<EnrollmentDto> RejectAsync(
        long enrollmentId,
        long adminUserId,
        CancellationToken cancellationToken = default)
    {
        return ReviewAsync(enrollmentId, adminUserId, EnrollmentStatus.Rejected, cancellationToken);
    }

    private async Task<EnrollmentDto> ReviewAsync(
        long enrollmentId,
        long adminUserId,
        EnrollmentStatus targetStatus,
        CancellationToken cancellationToken)
    {
        var enrollment = await dbContext.Enrollments
            .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId, cancellationToken)
            ?? throw new NotFoundException($"Enrollment with ID {enrollmentId} was not found.");

        if (enrollment.EnrollmentStatus != EnrollmentStatus.Pending)
        {
            throw new ConflictException(
                $"Only Pending enrollments can be reviewed. Current status: {enrollment.EnrollmentStatus}.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        enrollment.EnrollmentStatus = targetStatus;
        enrollment.ReviewedBy = adminUserId;
        enrollment.ReviewedAt = now < enrollment.RequestedAt ? enrollment.RequestedAt : now;
        enrollment.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadDtoAsync(enrollment.EnrollmentId, cancellationToken);
    }

    private async Task<EnrollmentDto> LoadDtoAsync(long enrollmentId, CancellationToken cancellationToken)
    {
        var loaded = await dbContext.Enrollments.AsNoTracking()
            .Include(e => e.Student)
            .Include(e => e.Reviewer)
            .Include(e => e.Offering).ThenInclude(o => o.Course)
            .FirstAsync(e => e.EnrollmentId == enrollmentId, cancellationToken);

        return AcademicHelpers.ToDto(loaded);
    }
}
