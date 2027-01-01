using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/courses")]
[Authorize]
public sealed class CoursesController(ICourseService courseService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<CourseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<CourseDto>>> GetAll(
        [FromQuery] CourseQueryParameters query,
        CancellationToken cancellationToken)
    {
        return Ok(await courseService.GetPagedAsync(query, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(CourseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        return Ok(await courseService.GetByIdAsync(id, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(typeof(CourseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseDto>> Create(
        [FromBody] CreateCourseRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await courseService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.CourseId }, created);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(CourseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseDto>> Update(
        long id,
        [FromBody] UpdateCourseRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await courseService.UpdateAsync(id, request, cancellationToken));
    }
}
