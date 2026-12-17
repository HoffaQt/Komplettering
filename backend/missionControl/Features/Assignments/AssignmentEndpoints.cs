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
        assignments.MapPost("/{id:guid}/courses", AddCourse).ProducesProblem(404);
        assignments.MapPut("/{id:guid}/courses/{courseId:guid}", UpdateCourse).ProducesProblem(404);
        assignments.MapPost("/{id:guid}/bookings", AddBooking).ProducesProblem(404);
        assignments.MapPut("/{id:guid}/bookings/{bookingId:guid}", UpdateBooking).ProducesProblem(404);
        assignments.MapDelete("/{id:guid}/bookings/{bookingId:guid}", DeleteBooking).ProducesProblem(404);
    }

    private static IQueryable<Assignment> WithCourses(AppDbContext db) =>
        db.Assignments.AsNoTracking().AsSingleQuery().Include(item => item.Courses).ThenInclude(course => course.Bookings);

    private static async Task<AssignmentView[]> List(AppDbContext db, CancellationToken cancellationToken)
    {
        var assignments = await WithCourses(db).OrderBy(item => item.Name).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        return assignments.Select(ToView).ToArray();
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> Get(Guid id, AppDbContext db, CancellationToken cancellationToken)
    {
        var assignment = await WithCourses(db).SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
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

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> AddCourse(Guid id, CourseInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Assignments.AnyAsync(item => item.Id == id, cancellationToken))
            return NotFound();

        db.Courses.Add(new Course
        {
            AssignmentId = id,
            Name = input.Name.Trim(),
            SoldHours = input.SoldHours!.Value,
            ContractAmountSek = input.ContractAmountSek!.Value
        });
        await db.SaveChangesAsync(cancellationToken);
        return await Get(id, db, cancellationToken);
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> UpdateCourse(Guid id, Guid courseId, CourseInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        var course = await ReportableCourses(db, id).SingleOrDefaultAsync(item => item.Id == courseId, cancellationToken);
        if (course is null)
            return NotFound();

        course.Name = input.Name.Trim();
        course.SoldHours = input.SoldHours!.Value;
        course.ContractAmountSek = input.ContractAmountSek!.Value;
        await db.SaveChangesAsync(cancellationToken);
        return await Get(id, db, cancellationToken);
    }

    private static IQueryable<Course> ReportableCourses(AppDbContext db, Guid id) =>
        db.Courses.Where(item => item.AssignmentId == id && !item.IsUnallocated);

    private static async Task<IResult> AddBooking(Guid id, BookingInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await ReportableCourses(db, id).AnyAsync(item => item.Id == input.CourseId, cancellationToken))
            return NotFound();

        if (input.WorkDate is null)
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["workDate"] = ["Ange arbetsdatum."] });

        db.ConsultantBookings.Add(new ConsultantBooking
        {
            CourseId = input.CourseId!.Value,
            ConsultantName = input.ConsultantName.Trim(),
            OrderedHours = input.OrderedHours!.Value,
            WorkDate = input.WorkDate
        });
        await db.SaveChangesAsync(cancellationToken);
        return await Get(id, db, cancellationToken);
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> UpdateBooking(Guid id, Guid bookingId, BookingInput input, AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await ReportableCourses(db, id).AnyAsync(item => item.Id == input.CourseId, cancellationToken))
            return NotFound();

        var bookings = db.ConsultantBookings.Where(item => item.Course.AssignmentId == id && item.Id == bookingId);
        var consultantName = input.ConsultantName.Trim();
        var orderedHours = input.OrderedHours!.Value;
        var updated = await bookings.ExecuteUpdateAsync(
            setters => setters.SetProperty(item => item.ConsultantName, consultantName)
                .SetProperty(item => item.OrderedHours, orderedHours)
                .SetProperty(item => item.CourseId, input.CourseId!.Value)
                .SetProperty(item => item.WorkDate, item => input.WorkDate ?? item.WorkDate),
            cancellationToken);
        return updated == 0 ? NotFound() : await Get(id, db, cancellationToken);
    }

    private static async Task<Results<Ok<AssignmentView>, ProblemHttpResult>> DeleteBooking(Guid id, Guid bookingId, AppDbContext db, CancellationToken cancellationToken)
    {
        var deleted = await db.ConsultantBookings
            .Where(item => item.Course.AssignmentId == id && item.Id == bookingId)
            .ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? NotFound() : await Get(id, db, cancellationToken);
    }

    private static ProblemHttpResult NotFound() => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound);

    private static AssignmentView ToView(Assignment assignment) => new(
        assignment.Id, assignment.Name, assignment.Customer, assignment.SoldHours, assignment.ContractAmountSek,
        assignment.Courses.SelectMany(course => course.Bookings)
        .OrderBy(booking => booking.ConsultantName).ThenBy(booking => booking.WorkDate).ThenBy(booking => booking.Id)
        .Select(booking => new BookingView(booking.Id, booking.ConsultantName, booking.OrderedHours, booking.CourseId, booking.WorkDate))
        .ToArray(),
        assignment.Courses.OrderBy(course => course.IsUnallocated)
        .ThenBy(course => course.Name)
        .ThenBy(course => course.Id)
        .Select(course => new CourseView(course.Id, course.Name, course.SoldHours, course.ContractAmountSek, course.IsUnallocated, course.Bookings.Sum(booking => booking.OrderedHours)))
        .ToArray());
}
