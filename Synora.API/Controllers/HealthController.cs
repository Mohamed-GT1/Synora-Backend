using Microsoft.AspNetCore.Mvc;
using Synora.Application.Interfaces;
using Synora.Infrastructure.Persistence;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ILogger<HealthController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetStatus()
    {
        return Ok(new
        {
            status = "Healthy",
            service = "Synora.API",
            utcNow = dateTimeProvider.UtcNow
        });
    }

    [HttpGet("db")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetDatabaseStatus(CancellationToken cancellationToken)
    {
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            if (!canConnect)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    status = "Unhealthy",
                    database = "SYNORA_db",
                    message = "Unable to connect to PostgreSQL. Verify the service is running and ConnectionStrings:DefaultConnection is set in user-secrets."
                });
            }

            return Ok(new
            {
                status = "Healthy",
                database = "SYNORA_db",
                utcNow = dateTimeProvider.UtcNow
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database connectivity check failed.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "Unhealthy",
                database = "SYNORA_db",
                message = "Database connectivity check failed. See server logs for details."
            });
        }
    }
}
