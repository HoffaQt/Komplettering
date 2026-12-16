using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using MissionControl.Data;

namespace MissionControl.Features.Assignments;

internal static class AssignmentEndpoints
{
    private const string GetAssignmentRoute = "GetAssignment";

    public static void MapAssignmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var assignments = endpoints.MapGroup("/api/assignments").WithTags("Assignments");

        assignments.MapGet("", List);
        assignments.MapGet("/{id:guid}", Get).WithName(GetAssignmentRoute).ProducesProblem(404);
        assignments.MapPost("", Create);
        assignments.MapPut("/{id:guid}", Update).ProducesProblem(404);
        assignments.MapPost("/{id:guid}/bookings", AddBooking).ProducesProblem(404);
        assignments.MapPut("/{id:guid}/bookings/{bookingId:guid}", UpdateBooking).ProducesProblem(404);
        assignments.MapDelete("/{id:guid}/bookings/{bookingId:guid}", DeleteBooking).ProducesProblem(404);
    }

    private static IQueryable<Assignment> WithBookings(AppDbContext db) =>
        db.Assignments.AsNoTracking().Include(item => item.Bookings);

    private static async Task<AssignmentView[]> List(AppDbContext db, CancellationToken cancellationToken)
    {
        var assignments = await WithBookings(db).OrderBy(item => item.Name).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        return assignments.Select(ToView).ToArray();
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> Get(Guid id, AppDbContext db, CancellationToken cancellationToken)
    {
        var assignment = await WithBookings(db).SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return assignment is null ? NotFound() : TypedResults.Ok(ToView(assignment));
    }

    private static async Task<CreatedAtRoute<AssignmentView>> Create(AssignmentInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        var assignment = new Assignment
        {
            Name = input.Name.Trim(),
            Customer = input.Customer.Trim(),
            SoldHours = input.SoldHours!.Value,
            ContractAmountSek = input.ContractAmountSek!.Value
        };
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.CreatedAtRoute(ToView(assignment), GetAssignmentRoute, new { id = assignment.Id });
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> Update(Guid id, AssignmentInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        var assignment = await db.Assignments.FindAsync([id], cancellationToken);
        if (assignment is null)
            return NotFound();

        assignment.Name = input.Name.Trim();
        assignment.Customer = input.Customer.Trim();
        assignment.SoldHours = input.SoldHours!.Value;
        assignment.ContractAmountSek = input.ContractAmountSek!.Value;
        await db.SaveChangesAsync(cancellationToken);
        return await Get(id, db, cancellationToken);
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> AddBooking(Guid id, BookingInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Assignments.AnyAsync(item => item.Id == id, cancellationToken))
            return NotFound();

        db.ConsultantBookings.Add(new ConsultantBooking
        {
            AssignmentId = id,
            ConsultantName = input.ConsultantName.Trim(),
            OrderedHours = input.OrderedHours!.Value
        });
        await db.SaveChangesAsync(cancellationToken);
        return await Get(id, db, cancellationToken);
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> UpdateBooking(Guid id, Guid bookingId, BookingInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        var bookings = db.ConsultantBookings.Where(item => item.AssignmentId == id && item.Id == bookingId);
        var consultantName = input.ConsultantName.Trim();
        var orderedHours = input.OrderedHours!.Value;
        var updated = await bookings.ExecuteUpdateAsync(
            setters => setters.SetProperty(item => item.ConsultantName, consultantName)
                .SetProperty(item => item.OrderedHours, orderedHours),
            cancellationToken);
        return updated == 0 ? NotFound() : await Get(id, db, cancellationToken);
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> DeleteBooking(Guid id, Guid bookingId, AppDbContext db, CancellationToken cancellationToken)
    {
        var deleted = await db.ConsultantBookings
            .Where(item => item.AssignmentId == id && item.Id == bookingId)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? NotFound() : await Get(id, db, cancellationToken);
    }

    private static ProblemHttpResult NotFound() => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound);

    private static AssignmentView ToView(Assignment assignment) => new(
        assignment.Id, assignment.Name, assignment.Customer, assignment.SoldHours, assignment.ContractAmountSek,
        assignment.Bookings.OrderBy(booking => booking.ConsultantName).ThenBy(booking => booking.Id)
            .Select(booking => new BookingView(booking.Id, booking.ConsultantName, booking.OrderedHours)).ToArray());
}
