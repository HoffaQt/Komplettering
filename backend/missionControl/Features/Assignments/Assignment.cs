namespace MissionControl.Features.Assignments;

public sealed class Assignment
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Customer { get; set; }
    public decimal SoldHours { get; set; }
    public decimal ContractAmountSek { get; set; }
    public List<Course> Courses { get; } = [];
}

public sealed class Course
{
    public Guid Id { get; set; }
    public Guid AssignmentId { get; set; }
    public required string Name { get; set; }
    public decimal SoldHours { get; set; }
    public decimal ContractAmountSek { get; set; }
    public bool IsUnallocated { get; set; }
    public List<ConsultantBooking> Bookings { get; } = [];
}

public sealed class ConsultantBooking
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public required string ConsultantName { get; set; }
    public decimal OrderedHours { get; set; }
    public DateOnly? WorkDate { get; set; }
}
