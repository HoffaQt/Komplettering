namespace MissionControl.Features.Assignments;

public sealed class Assignment
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Customer { get; set; }
    public decimal SoldHours { get; set; }
    public decimal ContractAmountSek { get; set; }
    public List<ConsultantBooking> Bookings { get; } = [];
}

public sealed class ConsultantBooking
{
    public Guid Id { get; set; }
    public Guid AssignmentId { get; set; }
    public required string ConsultantName { get; set; }
    public decimal OrderedHours { get; set; }
}
