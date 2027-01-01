using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Academic;

public sealed class CourseOfferingService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ICourseOfferingService
{
    public async Task<PagedResultDto<CourseOfferingDto>> GetPagedAsync(
        CourseOfferingQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.CourseOfferings
            .AsNoTracking()
            .Include(o => o.Course)
            .Include(o => o.Professor)
            .AsQueryable();

        if (currentUserRole == UserRole.Professor)
        {
            q = q.Where(o => o.ProfessorId == currentUserId);
        }
        else if (currentUserRole == UserRole.Student)
        {
            if (query.EnrolledOnly)
            {
                q = q.Where(o => o.Enrollments.Any(e =>
                    e.StudentId == currentUserId && e.EnrollmentStatus == EnrollmentStatus.Approved));
            }
            else
            {
                q = q.Where(o =>
                    o.OfferingStatus == OfferingStatus.Upcoming ||
                    o.OfferingStatus == OfferingStatus.Active ||
                    o.Enrollments.Any(e =>
                        e.StudentId == currentUserId && e.EnrollmentStatus == EnrollmentStatus.Approved));
            }
        }

        if (query.CourseId.HasValue)
            q = q.Where(o => o.CourseId == query.CourseId.Value);

        if (query.ProfessorId.HasValue && currentUserRole == UserRole.Administrator)
            q = q.Where(o => o.ProfessorId == query.ProfessorId.Value);

        if (!string.IsNullOrWhiteSpace(query.AcademicYear))
            q = q.Where(o => o.AcademicYear == query.AcademicYear.Trim());

        if (!string.IsNullOrWhiteSpace(query.Semester))
            q = q.Where(o => o.Semester == query.Semester.Trim());

        if (!string.IsNullOrWhiteSpace(query.Group))
            q = q.Where(o => o.Group == query.Group.Trim());

        if (query.Status.HasValue)
            q = q.Where(o => o.OfferingStatus == query.Status.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(o => o.Course.CourseCode)
            .ThenBy(o => o.AcademicYear)
            .ThenBy(o => o.Semester)
            .ThenBy(o => o.Group)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<CourseOfferingDto>(
            items.Select(AcademicHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    public async Task<CourseOfferingDto> GetByIdAsync(
        long offeringId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var offering = await dbContext.CourseOfferings
            .AsNoTracking()
            .Include(o => o.Course)
            .Include(o => o.Professor)
            .FirstOrDefaultAsync(o => o.OfferingId == offeringId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {offeringId} was not found.");

        if (currentUserRole == UserRole.Professor && offering.ProfessorId != currentUserId)
        {
            throw new ForbiddenException("You are not assigned to this course group.");
        }

        if (currentUserRole == UserRole.Student &&
            offering.OfferingStatus is not (OfferingStatus.Upcoming or OfferingStatus.Active))
        {
            var enrolled = await dbContext.Enrollments
                .AnyAsync(e => e.OfferingId == offeringId && e.StudentId == currentUserId, cancellationToken);
            if (!enrolled)
            {
                throw new ForbiddenException("You do not have access to this course group.");
            }
        }

        return AcademicHelpers.ToDto(offering);
    }

    public async Task<IReadOnlyList<EnrolledStudentDto>> GetEnrolledStudentsAsync(
        long offeringId,
        EnrollmentStatus? statusFilter,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var offering = await dbContext.CourseOfferings
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OfferingId == offeringId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {offeringId} was not found.");

        if (currentUserRole == UserRole.Professor && offering.ProfessorId != currentUserId)
        {
            throw new ForbiddenException("You are not assigned to this course group.");
        }

        var effectiveStatus = currentUserRole == UserRole.Professor
            ? EnrollmentStatus.Approved
            : statusFilter ?? EnrollmentStatus.Approved;

        return await dbContext.Enrollments
            .AsNoTracking()
            .Include(e => e.Student)
            .Where(e => e.OfferingId == offeringId && e.EnrollmentStatus == effectiveStatus)
            .OrderBy(e => e.Student.LastName)
            .ThenBy(e => e.Student.FirstName)
            .Select(e => new EnrolledStudentDto(
                e.EnrollmentId,
                e.StudentId,
                e.Student.UniversityId,
                e.Student.FirstName,
                e.Student.LastName,
                e.Student.Email,
                e.EnrollmentStatus,
                e.RequestedAt,
                e.ReviewedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<CourseOfferingDto> CreateAsync(
        CreateCourseOfferingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.OfferingStatus))
            throw new BadRequestException("Invalid offering status.");

        var courseExists = await dbContext.Courses
            .AnyAsync(c => c.CourseId == request.CourseId, cancellationToken);
        if (!courseExists)
            throw new NotFoundException($"Course with ID {request.CourseId} was not found.");

        await EnsureValidProfessorAsync(request.ProfessorId, cancellationToken);

        var year = request.AcademicYear.Trim();
        var semester = request.Semester.Trim();
        var group = request.Group.Trim();

        var duplicate = await dbContext.CourseOfferings.AnyAsync(o =>
            o.CourseId == request.CourseId &&
            o.AcademicYear == year &&
            o.Semester == semester &&
            o.Group == group, cancellationToken);
        if (duplicate)
            throw new ConflictException($"Group '{group}' already exists for this course in {year} / {semester}.");

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var offering = new CourseOffering
        {
            CourseId = request.CourseId,
            ProfessorId = request.ProfessorId,
            AcademicYear = year,
            Semester = semester,
            Group = group,
            Room = request.Room?.Trim(),
            LateThresholdMinutes = request.LateThresholdMinutes,
            OfferingStatus = request.OfferingStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.CourseOfferings.Add(offering);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadOfferingDtoAsync(offering.OfferingId, cancellationToken);
    }

    public async Task<CourseOfferingDto> UpdateAsync(
        long offeringId,
        UpdateCourseOfferingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.OfferingStatus))
            throw new BadRequestException("Invalid offering status.");

        var offering = await dbContext.CourseOfferings
            .FirstOrDefaultAsync(o => o.OfferingId == offeringId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {offeringId} was not found.");

        await EnsureValidProfessorAsync(request.ProfessorId, cancellationToken);

        var year = request.AcademicYear.Trim();
        var semester = request.Semester.Trim();
        var group = request.Group.Trim();

        var duplicate = await dbContext.CourseOfferings.AnyAsync(o =>
            o.OfferingId != offeringId &&
            o.CourseId == offering.CourseId &&
            o.AcademicYear == year &&
            o.Semester == semester &&
            o.Group == group, cancellationToken);
        if (duplicate)
            throw new ConflictException($"Another group '{group}' already exists for this course in {year} / {semester}.");

        offering.ProfessorId = request.ProfessorId;
        offering.AcademicYear = year;
        offering.Semester = semester;
        offering.Group = group;
        offering.Room = request.Room?.Trim();
        offering.OfferingStatus = request.OfferingStatus;
        offering.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadOfferingDtoAsync(offering.OfferingId, cancellationToken);
    }

    public async Task<CourseOfferingDto> UpdateAttendancePolicyAsync(
        long offeringId,
        UpdateAttendancePolicyRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var offering = await dbContext.CourseOfferings
            .FirstOrDefaultAsync(o => o.OfferingId == offeringId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {offeringId} was not found.");

        if (currentUserRole == UserRole.Professor && offering.ProfessorId != currentUserId)
        {
            throw new ForbiddenException("You are not assigned to this course group.");
        }

        if (request.LateThresholdMinutes is < 0 or > 180)
        {
            throw new BadRequestException("LateThresholdMinutes must be between 0 and 180, or null to use the system default.");
        }

        offering.LateThresholdMinutes = request.LateThresholdMinutes;
        offering.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadOfferingDtoAsync(offering.OfferingId, cancellationToken);
    }

    private async Task EnsureValidProfessorAsync(long professorId, CancellationToken cancellationToken)
    {
        var professor = await dbContext.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == professorId, cancellationToken)
            ?? throw new NotFoundException($"Professor with ID {professorId} was not found.");

        if (professor.Role != UserRole.Professor)
            throw new BadRequestException("Assigned user must have the Professor role.");

        if (professor.AccountStatus != AccountStatus.Active)
            throw new BadRequestException("Assigned professor account must be Active.");
    }

    private async Task<CourseOfferingDto> LoadOfferingDtoAsync(long offeringId, CancellationToken cancellationToken)
    {
        var loaded = await dbContext.CourseOfferings.AsNoTracking()
            .Include(o => o.Course)
            .Include(o => o.Professor)
            .FirstAsync(o => o.OfferingId == offeringId, cancellationToken);

        return AcademicHelpers.ToDto(loaded);
    }
}
