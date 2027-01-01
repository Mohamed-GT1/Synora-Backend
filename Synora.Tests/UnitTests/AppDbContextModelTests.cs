using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Infrastructure.Persistence;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Tests.UnitTests;

public class AppDbContextModelTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=SYNORA_db;Username=postgres;Password=dummy")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void Model_ContainsAll16ExpectedTables()
    {
        using var context = CreateContext();
        var tableNames = context.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .OrderBy(n => n)
            .ToArray();

        string[] expected =
        [
            "ai_conversation",
            "ai_message",
            "attendance_accident",
            "attendance_record",
            "course",
            "course_offering",
            "enrollment",
            "face_representation",
            "lecture_schedule",
            "lecture_session",
            "lookup_restricted_values",
            "notification",
            "refresh_token",
            "reminder",
            "task",
            "users"
        ];

        Assert.Equal(expected, tableNames);
    }

    [Fact]
    public void Model_AllEnumsAreShortBackedAndMappedToSmallint()
    {
        using var context = CreateContext();

        foreach (var entityType in context.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (!clrType.IsEnum)
                {
                    continue;
                }

                Assert.Equal(typeof(short), Enum.GetUnderlyingType(clrType));
                Assert.Equal("smallint", property.GetColumnType());
            }
        }
    }

    [Fact]
    public void Model_AllDateTimePropertiesMapToTimestampWithoutTimeZone()
    {
        using var context = CreateContext();

        foreach (var entityType in context.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (clrType != typeof(DateTime))
                {
                    continue;
                }

                Assert.Equal("timestamp without time zone", property.GetColumnType());
            }
        }
    }

    [Fact]
    public void Model_SpecialColumnTypesAndNullabilityMatchDatabaseSchema()
    {
        using var context = CreateContext();

        var faceEmbeddings = context.Model.FindEntityType(typeof(FaceRepresentation))!
            .FindProperty(nameof(FaceRepresentation.FaceEmbeddings))!;
        Assert.Equal("jsonb", faceEmbeddings.GetColumnType());
        Assert.Equal("face_embeddings", faceEmbeddings.GetColumnName());

        var presencePercentage = context.Model.FindEntityType(typeof(AttendanceRecord))!
            .FindProperty(nameof(AttendanceRecord.PresencePercentage))!;
        Assert.Equal("numeric(5,2)", presencePercentage.GetColumnType());
        Assert.True(presencePercentage.IsNullable);

        var group = context.Model.FindEntityType(typeof(CourseOffering))!
            .FindProperty(nameof(CourseOffering.Group))!;
        Assert.Equal("group_name", group.GetColumnName());
        Assert.False(group.IsNullable);
        Assert.Equal("1", group.GetDefaultValue());

        var reminderEntity = context.Model.FindEntityType(typeof(Reminder))!;
        Assert.True(reminderEntity.FindProperty(nameof(Reminder.TaskId))!.IsNullable);
        Assert.True(reminderEntity.FindProperty(nameof(Reminder.SessionId))!.IsNullable);

        var notificationEntity = context.Model.FindEntityType(typeof(Notification))!;
        Assert.True(notificationEntity.FindProperty(nameof(Notification.ReminderId))!.IsNullable);

        var lookupId = context.Model.FindEntityType(typeof(LookupRestrictedValue))!
            .FindProperty(nameof(LookupRestrictedValue.LookupId))!;
        Assert.Equal(typeof(int), lookupId.ClrType);
        Assert.Equal(ValueGenerated.OnAdd, lookupId.ValueGenerated);
    }

    [Fact]
    public void Model_AllExpectedUniqueIndexesExist()
    {
        using var context = CreateContext();
        var uniqueIndexNames = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetIndexes())
            .Where(i => i.IsUnique)
            .Select(i => i.GetDatabaseName())
            .OrderBy(n => n)
            .ToArray();

        string[] expected =
        [
            "course_course_code_key",
            "face_representation_user_id_key",
            "uq_attendance_session_student",
            "uq_enrollment_student_offering",
            "uq_lookup_category_value",
            "uq_offering_course_term_group",
            "uq_refresh_token_hash",
            "uq_session_offering_start",
            "users_email_key",
            "users_university_id_key"
        ];

        Assert.Equal(expected, uniqueIndexNames);
    }

    [Fact]
    public void Model_AllForeignKeysUseNoActionDeleteBehavior()
    {
        using var context = CreateContext();

        foreach (var fk in context.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            Assert.Equal(DeleteBehavior.NoAction, fk.DeleteBehavior);
        }
    }

    [Fact]
    public void Enums_PreserveExactSpecNumericMappings()
    {
        Assert.Equal((short)1, (short)UserRole.Student);
        Assert.Equal((short)2, (short)UserRole.Professor);
        Assert.Equal((short)3, (short)UserRole.Administrator);

        Assert.Equal((short)1, (short)AccountStatus.Active);
        Assert.Equal((short)2, (short)AccountStatus.Suspended);
        Assert.Equal((short)3, (short)AccountStatus.Deactivated);
        Assert.Equal((short)4, (short)AccountStatus.PendingApproval);
        Assert.Equal((short)5, (short)AccountStatus.Rejected);

        Assert.Equal((short)1, (short)OfferingStatus.Upcoming);
        Assert.Equal((short)4, (short)OfferingStatus.Cancelled);

        Assert.Equal((short)1, (short)EnrollmentStatus.Pending);
        Assert.Equal((short)4, (short)EnrollmentStatus.Withdrawn);

        Assert.Equal((short)1, (short)LectureSessionStatus.Scheduled);
        Assert.Equal((short)4, (short)LectureSessionStatus.Cancelled);

        Assert.Equal((short)1, (short)DayOfWeekValue.Sunday);
        Assert.Equal((short)7, (short)DayOfWeekValue.Saturday);

        Assert.Equal((short)1, (short)AttendanceStatus.Present);
        Assert.Equal((short)4, (short)AttendanceStatus.Excused);

        Assert.Equal((short)1, (short)VerificationMethod.FaceRecognition);
        Assert.Equal((short)2, (short)VerificationMethod.Manual);

        Assert.Equal((short)1, (short)AttendanceIncidentType.FaceRecognitionFailure);
        Assert.Equal((short)4, (short)AttendanceIncidentType.Other);

        Assert.Equal((short)1, (short)AttendanceIncidentStatus.Open);
        Assert.Equal((short)4, (short)AttendanceIncidentStatus.Rejected);

        Assert.Equal((short)1, (short)TaskSourceType.Manual);
        Assert.Equal((short)2, (short)TaskSourceType.AI);

        Assert.Equal((short)1, (short)TaskPriority.Low);
        Assert.Equal((short)4, (short)TaskPriority.Urgent);

        Assert.Equal((short)1, (short)DomainTaskStatus.Pending);
        Assert.Equal((short)4, (short)DomainTaskStatus.Cancelled);

        Assert.Equal((short)1, (short)ReminderStatus.Scheduled);
        Assert.Equal((short)3, (short)ReminderStatus.Cancelled);

        Assert.Equal((short)1, (short)NotificationType.Reminder);
        Assert.Equal((short)3, (short)NotificationType.General);

        Assert.Equal((short)1, (short)MessageSenderType.User);
        Assert.Equal((short)2, (short)MessageSenderType.Assistant);
    }
}
