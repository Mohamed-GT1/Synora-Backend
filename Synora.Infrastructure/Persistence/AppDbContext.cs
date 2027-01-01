using Microsoft.EntityFrameworkCore;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<LookupRestrictedValue> LookupRestrictedValues => Set<LookupRestrictedValue>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseOffering> CourseOfferings => Set<CourseOffering>();
    public DbSet<LectureSchedule> LectureSchedules => Set<LectureSchedule>();
    public DbSet<LectureSession> LectureSessions => Set<LectureSession>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<FaceRepresentation> FaceRepresentations => Set<FaceRepresentation>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AiConversation> AiConversations => Set<AiConversation>();
    public DbSet<AiMessage> AiMessages => Set<AiMessage>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<AttendanceIncident> AttendanceIncidents => Set<AttendanceIncident>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
