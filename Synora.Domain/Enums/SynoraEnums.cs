namespace Synora.Domain.Enums;

public enum UserRole : short
{
    Student = 1,
    Professor = 2,
    Administrator = 3
}

public enum AccountStatus : short
{
    Active = 1,
    Suspended = 2,
    Deactivated = 3,
    PendingApproval = 4,
    Rejected = 5
}

public enum OfferingStatus : short
{
    Upcoming = 1,
    Active = 2,
    Completed = 3,
    Cancelled = 4
}

public enum EnrollmentStatus : short
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Withdrawn = 4
}

public enum LectureSessionStatus : short
{
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum DayOfWeekValue : short
{
    Sunday = 1,
    Monday = 2,
    Tuesday = 3,
    Wednesday = 4,
    Thursday = 5,
    Friday = 6,
    Saturday = 7
}

public enum AttendanceStatus : short
{
    Present = 1,
    Late = 2,
    Absent = 3,
    Excused = 4
}

public enum VerificationMethod : short
{
    FaceRecognition = 1,
    Manual = 2
}

public enum AttendanceIncidentType : short
{
    FaceRecognitionFailure = 1,
    IncorrectAttendance = 2,
    MissingAttendance = 3,
    Other = 4
}

public enum AttendanceIncidentStatus : short
{
    Open = 1,
    UnderReview = 2,
    Resolved = 3,
    Rejected = 4
}

public enum TaskSourceType : short
{
    Manual = 1,
    AI = 2
}

public enum TaskPriority : short
{
    Low = 1,
    Medium = 2,
    High = 3,
    Urgent = 4
}

public enum TaskStatus : short
{
    Pending = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum ReminderStatus : short
{
    Scheduled = 1,
    Sent = 2,
    Cancelled = 3
}

public enum NotificationType : short
{
    Reminder = 1,
    Attendance = 2,
    General = 3
}

public enum MessageSenderType : short
{
    User = 1,
    Assistant = 2
}
