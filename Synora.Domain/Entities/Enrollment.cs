using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class Enrollment
{
    public long EnrollmentId { get; set; }
    public long StudentId { get; set; }
    public long OfferingId { get; set; }
    public long? ReviewedBy { get; set; }
    public EnrollmentStatus EnrollmentStatus { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User Student { get; set; } = null!;
    public CourseOffering Offering { get; set; } = null!;
    public User? Reviewer { get; set; }
}
