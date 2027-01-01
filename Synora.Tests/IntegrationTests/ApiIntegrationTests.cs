using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;

namespace Synora.Tests.IntegrationTests;

public sealed class SynoraApiFactory : WebApplicationFactory<Program>
{
    public const string TestIssuer = "Synora.API.Tests";
    public const string TestAudience = "Synora.Clients.Tests";
    // Ephemeral test-only key; never used outside in-memory integration tests.
    public const string TestSigningKey = "integration-test-only-signing-key-32-chars-minimum!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Port=5432;Database=SYNORA_db;Username=postgres;Password=unused");
        builder.UseSetting("Jwt:Issuer", TestIssuer);
        builder.UseSetting("Jwt:Audience", TestAudience);
        builder.UseSetting("Jwt:SecretKey", TestSigningKey);
        builder.UseSetting("Reminders:WorkerEnabled", "false");
        builder.UseSetting("Cors:AllowedOrigins:0", "http://localhost:3000");
    }

    public HttpClient CreateAuthenticatedClient(long userId, string role)
    {
        var client = CreateClient();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }
}

public class ApiIntegrationTests(SynoraApiFactory factory) : IClassFixture<SynoraApiFactory>
{
    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("Synora.API", json.RootElement.GetProperty("service").GetString());
    }

    [Fact]
    public async Task Swagger_ExposesAllExpectedApiRoutes()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = json.RootElement.GetProperty("paths").EnumerateObject()
            .Select(p => p.Name)
            .ToList();

        string[] expectedPrefixes =
        [
            "/api/health",
            "/api/auth/",
            "/api/users",
            "/api/courses",
            "/api/course-offerings",
            "/api/enrollments",
            "/api/lecture-schedules",
            "/api/lecture-sessions",
            "/api/face-registration",
            "/api/attendance",
            "/api/attendance-incidents",
            "/api/tasks",
            "/api/reminders",
            "/api/notifications",
            "/api/ai/conversations"
        ];

        foreach (var prefix in expectedPrefixes)
        {
            Assert.Contains(paths, p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public async Task Cors_AllowsConfiguredOrigin()
    {
        var client = factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/health");
        request.Headers.Add("Origin", "http://localhost:3000");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        Assert.Contains("http://localhost:3000", values);
    }

    [Theory]
    [InlineData("/api/users/me")]
    [InlineData("/api/courses")]
    [InlineData("/api/course-offerings")]
    [InlineData("/api/enrollments/my")]
    [InlineData("/api/lecture-schedules")]
    [InlineData("/api/lecture-sessions")]
    [InlineData("/api/face-registration/status")]
    [InlineData("/api/attendance/my")]
    [InlineData("/api/attendance-incidents/my")]
    [InlineData("/api/tasks")]
    [InlineData("/api/reminders")]
    [InlineData("/api/notifications")]
    [InlineData("/api/ai/conversations")]
    public async Task ProtectedEndpoints_RejectAnonymousWith401(string path)
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/users", "Student")]
    [InlineData("GET", "/api/users", "Professor")]
    [InlineData("GET", "/api/users/pending", "Student")]
    [InlineData("GET", "/api/enrollments", "Student")]
    [InlineData("GET", "/api/enrollments", "Professor")]
    [InlineData("POST", "/api/enrollments/1/approve", "Professor")]
    [InlineData("POST", "/api/enrollments/1/reject", "Professor")]
    [InlineData("GET", "/api/tasks", "Professor")]
    [InlineData("GET", "/api/tasks", "Administrator")]
    [InlineData("GET", "/api/reminders", "Professor")]
    [InlineData("GET", "/api/reminders", "Administrator")]
    [InlineData("GET", "/api/ai/conversations", "Professor")]
    [InlineData("GET", "/api/ai/conversations", "Administrator")]
    [InlineData("POST", "/api/attendance/manual", "Student")]
    [InlineData("GET", "/api/attendance/statistics/offering/1", "Student")]
    [InlineData("GET", "/api/attendance-incidents", "Student")]
    [InlineData("POST", "/api/attendance-incidents/1/resolve", "Student")]
    [InlineData("POST", "/api/lecture-sessions", "Student")]
    [InlineData("POST", "/api/courses", "Professor")]
    [InlineData("POST", "/api/course-offerings", "Professor")]
    public async Task RoleRestrictedEndpoints_RejectUnauthorizedRolesWith403(
        string method,
        string path,
        string role)
    {
        var client = factory.CreateAuthenticatedClient(9999, role);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method is "POST" or "PUT" or "PATCH")
        {
            request.Content = JsonContent.Create(new { });
        }

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task InvalidTaskRequest_Returns400ValidationProblem()
    {
        var client = factory.CreateAuthenticatedClient(9999, "Student");
        var response = await client.PostAsJsonAsync("/api/tasks", new
        {
            title = "",
            estimatedDuration = 0
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidAcceptAiTasksRequest_Returns400ValidationProblem()
    {
        var client = factory.CreateAuthenticatedClient(9999, "Student");
        var response = await client.PostAsJsonAsync("/api/ai/conversations/1/accept-tasks", new
        {
            tasks = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
