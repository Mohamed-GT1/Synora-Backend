using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Academic;

public sealed class CourseService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ICourseService
{
    public async Task<PagedResultDto<CourseDto>> GetPagedAsync(
        CourseQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.Courses.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(c =>
                c.CourseCode.ToLower().Contains(term) ||
                c.CourseName.ToLower().Contains(term));
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(c => c.CourseCode)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new CourseDto(c.CourseId, c.CourseCode, c.CourseName, c.Description, c.CreatedAt, c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<CourseDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<CourseDto> GetByIdAsync(long courseId, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CourseId == courseId, cancellationToken)
            ?? throw new NotFoundException($"Course with ID {courseId} was not found.");

        return AcademicHelpers.ToDto(course);
    }

    public async Task<CourseDto> CreateAsync(CreateCourseRequestDto request, CancellationToken cancellationToken = default)
    {
        var code = request.CourseCode.Trim().ToUpperInvariant();
        var exists = await dbContext.Courses
            .AnyAsync(c => c.CourseCode.ToLower() == code.ToLower(), cancellationToken);
        if (exists)
        {
            throw new ConflictException($"A course with code '{code}' already exists.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var course = new Course
        {
            CourseCode = code,
            CourseName = request.CourseName.Trim(),
            Description = request.Description?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync(cancellationToken);
        return AcademicHelpers.ToDto(course);
    }

    public async Task<CourseDto> UpdateAsync(long courseId, UpdateCourseRequestDto request, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .FirstOrDefaultAsync(c => c.CourseId == courseId, cancellationToken)
            ?? throw new NotFoundException($"Course with ID {courseId} was not found.");

        var code = request.CourseCode.Trim().ToUpperInvariant();
        var duplicate = await dbContext.Courses
            .AnyAsync(c => c.CourseId != courseId && c.CourseCode.ToLower() == code.ToLower(), cancellationToken);
        if (duplicate)
        {
            throw new ConflictException($"Another course with code '{code}' already exists.");
        }

        course.CourseCode = code;
        course.CourseName = request.CourseName.Trim();
        course.Description = request.Description?.Trim();
        course.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return AcademicHelpers.ToDto(course);
    }
}
