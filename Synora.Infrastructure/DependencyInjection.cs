using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Synora.Application.Interfaces;
using Synora.Infrastructure.Academic;
using Synora.Infrastructure.AI;
using Synora.Infrastructure.Attendance;
using Synora.Infrastructure.Authentication;
using Synora.Infrastructure.BackgroundServices;
using Synora.Infrastructure.Persistence;
using Synora.Infrastructure.Productivity;
using Synora.Infrastructure.Time;

namespace Synora.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'ConnectionStrings:DefaultConnection' is not configured.");
        }

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<AttendanceOptions>(configuration.GetSection(AttendanceOptions.SectionName));
        services.Configure<ReminderWorkerOptions>(configuration.GetSection(ReminderWorkerOptions.SectionName));

        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddScoped<IFaceRecognitionClient, NotConfiguredFaceRecognitionClient>();
        services.AddScoped<IProductivityAiClient, NotConfiguredProductivityAiClient>();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<DevPasswordSeeder>();

        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<ICourseOfferingService, CourseOfferingService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<ILectureScheduleService, LectureScheduleService>();
        services.AddScoped<ILectureSessionService, LectureSessionService>();

        services.AddScoped<IFaceRegistrationService, FaceRegistrationService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<IAttendanceIncidentService, AttendanceIncidentService>();

        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IReminderService, ReminderService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ReminderProcessor>();
        services.AddHostedService<ReminderWorkerService>();

        services.AddScoped<IAiConversationService, AiConversationService>();

        return services;
    }
}
