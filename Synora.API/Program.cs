using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Synora.API.Middleware;
using Synora.API.Services;
using Synora.Application;
using Synora.Application.Interfaces;
using Synora.Infrastructure;
using Synora.Infrastructure.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddProblemDetails();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var hasValidSecretKey = !string.IsNullOrWhiteSpace(jwtOptions.SecretKey) && jwtOptions.SecretKey.Length >= 32;

// Allow the dev-only --seed-dev-passwords command to run before Jwt:SecretKey is checked.
var seedFlagIndex = Array.IndexOf(args, "--seed-dev-passwords");
if (seedFlagIndex < 0 && !hasValidSecretKey)
{
    throw new InvalidOperationException(
        "Jwt:SecretKey must be configured (at least 32 characters) in user-secrets or environment variables.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = hasValidSecretKey
                ? new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey))
                : null,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var hasCorsOrigins = allowedOrigins.Any(o => !string.IsNullOrWhiteSpace(o));
const string CorsPolicyName = "SynoraFrontendCors";
if (hasCorsOrigins)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(CorsPolicyName, policy =>
        {
            policy.WithOrigins(allowedOrigins.Where(o => !string.IsNullOrWhiteSpace(o)).ToArray())
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Synora API",
        Version = "v1",
        Description = "Central ASP.NET Core Web API for Synora – AI Smart Attendance & Productivity Assistant."
    });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter your JWT access token (without 'Bearer ' prefix).",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = JwtBearerDefaults.AuthenticationScheme
        }
    };

    options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, securityScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
});

var app = builder.Build();

if (seedFlagIndex >= 0)
{
    if (!app.Environment.IsDevelopment())
    {
        Console.Error.WriteLine("ERROR: --seed-dev-passwords is allowed only in the Development environment.");
        Environment.ExitCode = 1;
        return;
    }

    var password = seedFlagIndex + 1 < args.Length ? args[seedFlagIndex + 1] : null;
    if (string.IsNullOrWhiteSpace(password))
    {
        Console.Error.WriteLine("Usage: dotnet run --project Synora.API -- --seed-dev-passwords \"<password>\"");
        Environment.ExitCode = 1;
        return;
    }

    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DevPasswordSeeder>();
    var updated = await seeder.ReplacePlaceholderHashesAsync(password);
    Console.WriteLine($"Updated password hashes for {updated} placeholder user account(s).");
    return;
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Synora API v1");
    });
}

app.UseHttpsRedirection();

if (hasCorsOrigins)
{
    app.UseCors(CorsPolicyName);
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
