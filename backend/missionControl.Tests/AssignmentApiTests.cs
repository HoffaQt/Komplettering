using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionControl.Data;
using MissionControl.Features.Assignments;

namespace MissionControl.Tests;

[TestClass]
public sealed class AssignmentApiTests
{
    private const string AssignmentsUrl = "/api/assignments";
    private readonly Dictionary<Guid, Guid> _courses = [];
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _factory = new AssignmentApiFactory(_connection);
        _client = _factory.CreateClient();

        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
    }

    [TestCleanup]
    public async Task CleanupAsync()
    {
        _client?.Dispose();
        if (_factory is not null)
            await _factory.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [TestMethod]
    public async Task CreateAssignmentReturnsLocationAndPersistsTrimmedFields()
    {
        var emptyList = await _client.GetFromJsonAsync<JsonElement>(AssignmentsUrl);
        Assert.AreEqual(0, emptyList.GetArrayLength());

        using var created = await _client.PostAsJsonAsync(AssignmentsUrl, new
        {
            name = "  Utredning  ",
            customer = "  Beställare  ",
            soldHours = 10.25m,
            contractAmountSek = 1250.50m
        });
        var assignment = await ReadAssignmentAsync(created, HttpStatusCode.Created);
        var id = assignment.GetProperty("id").GetGuid();
        Assert.AreNotEqual(Guid.Empty, id);
        Assert.IsNotNull(created.Headers.Location);
        StringAssert.EndsWith(created.Headers.Location.ToString(), $"{AssignmentsUrl}/{id}");

        var stored = await _client.GetFromJsonAsync<JsonElement>(created.Headers.Location);
        Assert.AreEqual(id, stored.GetProperty("id").GetGuid());
        Assert.AreEqual("Utredning", stored.GetProperty("name").GetString());
        Assert.AreEqual("Beställare", stored.GetProperty("customer").GetString());
        Assert.AreEqual(10.25m, stored.GetProperty("soldHours").GetDecimal());
        Assert.AreEqual(1250.50m, stored.GetProperty("contractAmountSek").GetDecimal());
        Assert.AreEqual(0, stored.GetProperty("bookings").GetArrayLength());
        AssertHours(stored, 0m, 0m);
    }

    [TestMethod]
    public async Task ListAssignmentsSortsByNameAndIncludesBookings()
    {
        var laterId = await CreateAssignmentAsync("Zebra");
        var earlierId = await CreateAssignmentAsync("Alfa");
        using var booking = await _client.PostAsJsonAsync($"{AssignmentsUrl}/{earlierId}/bookings",
            Report(earlierId, "Liv", 12.5m));
        Assert.AreEqual(HttpStatusCode.OK, booking.StatusCode);

        var assignments = await _client.GetFromJsonAsync<JsonElement>(AssignmentsUrl);
        Assert.AreEqual(2, assignments.GetArrayLength());
        Assert.AreEqual(earlierId, assignments[0].GetProperty("id").GetGuid());
        Assert.AreEqual(laterId, assignments[1].GetProperty("id").GetGuid());
        Assert.AreEqual("Liv", assignments[0].GetProperty("bookings")[0].GetProperty("consultantName").GetString());
        AssertHours(assignments[0], 12.5m, 0m);
    }

    [TestMethod]
    public async Task BookingChangesRecalculateHoursAndPersist()
    {
        var id = await CreateAssignmentAsync("Utredning");
        var assignmentUrl = $"{AssignmentsUrl}/{id}";
        var bookingsUrl = $"{assignmentUrl}/bookings";

        using var first = await _client.PostAsJsonAsync(bookingsUrl,
            Report(id, "Zara", 60.25m));
        AssertHours(await ReadAssignmentAsync(first, HttpStatusCode.OK), 60.25m, 0m);

        using var second = await _client.PostAsJsonAsync(bookingsUrl,
            Report(id, "  Ada  ", 39.75m));
        var atLimit = await ReadAssignmentAsync(second, HttpStatusCode.OK);
        AssertHours(atLimit, 100m, 0m);
        var bookings = atLimit.GetProperty("bookings");
        Assert.AreEqual(2, bookings.GetArrayLength());
        Assert.AreEqual("Ada", bookings[0].GetProperty("consultantName").GetString());
        Assert.AreEqual("Zara", bookings[1].GetProperty("consultantName").GetString());
        var secondBookingUrl = $"{bookingsUrl}/{bookings[0].GetProperty("id").GetGuid()}";

        using var updateBooking = await _client.PutAsJsonAsync(secondBookingUrl,
            Report(id, "  Bea  ", 45m));
        var overbooked = await ReadAssignmentAsync(updateBooking, HttpStatusCode.OK);
        AssertHours(overbooked, 105.25m, 5.25m);
        Assert.AreEqual("Bea", overbooked.GetProperty("bookings")[0].GetProperty("consultantName").GetString());

        using var updateAssignment = await _client.PutAsJsonAsync(assignmentUrl,
            new { name = "  Förstudie  ", customer = "  Ny kund  ", soldHours = 105.25m, contractAmountSek = 0m });
        AssertHours(await ReadAssignmentAsync(updateAssignment, HttpStatusCode.OK), 105.25m, 0m);

        using var deleteBooking = await _client.DeleteAsync(secondBookingUrl);
        AssertHours(await ReadAssignmentAsync(deleteBooking, HttpStatusCode.OK), 60.25m, 0m);

        var stored = await _client.GetFromJsonAsync<JsonElement>(assignmentUrl);
        Assert.AreEqual("Förstudie", stored.GetProperty("name").GetString());
        Assert.AreEqual("Ny kund", stored.GetProperty("customer").GetString());
        Assert.AreEqual(105.25m, stored.GetProperty("soldHours").GetDecimal());
        Assert.AreEqual(0m, stored.GetProperty("contractAmountSek").GetDecimal());
        Assert.AreEqual(1, stored.GetProperty("bookings").GetArrayLength());
        Assert.AreEqual("Zara", stored.GetProperty("bookings")[0].GetProperty("consultantName").GetString());
        AssertHours(stored, 60.25m, 0m);
    }

    [TestMethod]
    public async Task MissingAssignmentsReturnNotFound()
    {
        var assignmentUrl = $"{AssignmentsUrl}/{Guid.NewGuid()}";
        using var get = await _client.GetAsync(assignmentUrl);
        using var update = await _client.PutAsJsonAsync(assignmentUrl,
            new { name = "Utredning", customer = "Kund", soldHours = 100m, contractAmountSek = 0m });
        using var createBooking = await _client.PostAsJsonAsync($"{assignmentUrl}/bookings",
            new { consultantName = "Ada", orderedHours = 12m, courseId = Guid.NewGuid(), workDate = "2026-12-14" });

        await AssertNotFoundAsync(get);
        await AssertNotFoundAsync(update);
        await AssertNotFoundAsync(createBooking);
    }

    [TestMethod]
    public async Task BookingCannotBeUpdatedOrDeletedThroughAnotherAssignment()
    {
        var ownerId = await CreateAssignmentAsync("Ägare");
        var otherId = await CreateAssignmentAsync("Annat uppdrag");
        var ownerUrl = $"{AssignmentsUrl}/{ownerId}";

        using var created = await _client.PostAsJsonAsync($"{ownerUrl}/bookings",
            Report(ownerId, "Ada", 12m));
        var owner = await ReadAssignmentAsync(created, HttpStatusCode.OK);
        var bookingId = owner.GetProperty("bookings")[0].GetProperty("id").GetGuid();
        var wrongUrl = $"{AssignmentsUrl}/{otherId}/bookings/{bookingId}";

        using var update = await _client.PutAsJsonAsync(wrongUrl,
            Report(otherId, "Bea", 20m));
        using var delete = await _client.DeleteAsync(wrongUrl);
        await AssertNotFoundAsync(update);
        await AssertNotFoundAsync(delete);

        var stored = await _client.GetFromJsonAsync<JsonElement>(ownerUrl);
        Assert.AreEqual(1, stored.GetProperty("bookings").GetArrayLength());
        Assert.AreEqual("Ada", stored.GetProperty("bookings")[0].GetProperty("consultantName").GetString());
        AssertHours(stored, 12m, 0m);
    }

    [TestMethod]
    [DataRow("""{"name":" ","customer":"Kund","soldHours":10,"contractAmountSek":0}""", "name")]
    [DataRow("""{"name":"Uppdrag","soldHours":10,"contractAmountSek":0}""", "customer")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","contractAmountSek":0}""", "soldHours")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","soldHours":0,"contractAmountSek":0}""", "soldHours")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","soldHours":10.001,"contractAmountSek":0}""", "soldHours")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","soldHours":100000000,"contractAmountSek":0}""", "soldHours")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","soldHours":10}""", "contractAmountSek")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","soldHours":10,"contractAmountSek":-0.01}""", "contractAmountSek")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","soldHours":10,"contractAmountSek":1.001}""", "contractAmountSek")]
    [DataRow("""{"name":"Uppdrag","customer":"Kund","soldHours":10,"contractAmountSek":10000000000}""", "contractAmountSek")]
    public async Task CreateAssignmentRejectsInvalidFields(string json, string field)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(AssignmentsUrl, content);
        await AssertValidationErrorAsync(response, field);

        var assignments = await _client.GetFromJsonAsync<JsonElement>(AssignmentsUrl);
        Assert.AreEqual(0, assignments.GetArrayLength());
    }

    [TestMethod]
    [DataRow("""{"orderedHours":10}""", "consultantName")]
    [DataRow("""{"consultantName":"Ada"}""", "orderedHours")]
    [DataRow("""{"consultantName":"Ada","orderedHours":0}""", "orderedHours")]
    [DataRow("""{"consultantName":"Ada","orderedHours":10.001}""", "orderedHours")]
    [DataRow("""{"consultantName":"Ada","orderedHours":100000000}""", "orderedHours")]
    public async Task AddBookingRejectsInvalidFields(string json, string field)
    {
        var id = await CreateAssignmentAsync("Uppdrag");
        var assignmentUrl = $"{AssignmentsUrl}/{id}";
        var report = JsonNode.Parse(json)!.AsObject();
        report["courseId"] = _courses[id].ToString();
        report["workDate"] = "2026-12-14";
        using var response = await _client.PostAsJsonAsync($"{assignmentUrl}/bookings", report);
        await AssertValidationErrorAsync(response, field);

        var stored = await _client.GetFromJsonAsync<JsonElement>(assignmentUrl);
        Assert.AreEqual(0, stored.GetProperty("bookings").GetArrayLength());
    }

    [TestMethod]
    public async Task UpdateAssignmentRejectsLongNameAndPreservesStoredValues()
    {
        var id = await CreateAssignmentAsync("Uppdrag");
        var assignmentUrl = $"{AssignmentsUrl}/{id}";

        using var update = await _client.PutAsJsonAsync(assignmentUrl,
            new { name = new string('A', 151), customer = "Ny kund", soldHours = 40m, contractAmountSek = 200m });
        await AssertValidationErrorAsync(update, "name");

        var stored = await _client.GetFromJsonAsync<JsonElement>(assignmentUrl);
        Assert.AreEqual("Uppdrag", stored.GetProperty("name").GetString());
        Assert.AreEqual("Kund", stored.GetProperty("customer").GetString());
        Assert.AreEqual(100m, stored.GetProperty("soldHours").GetDecimal());
        Assert.AreEqual(0m, stored.GetProperty("contractAmountSek").GetDecimal());
    }

    [TestMethod]
    public async Task UpdateBookingRejectsInvalidHoursAndPreservesStoredValues()
    {
        var id = await CreateAssignmentAsync("Uppdrag");
        var assignmentUrl = $"{AssignmentsUrl}/{id}";
        using var created = await _client.PostAsJsonAsync($"{assignmentUrl}/bookings",
            Report(id, "Ada", 12m));
        var assignment = await ReadAssignmentAsync(created, HttpStatusCode.OK);
        var bookingId = assignment.GetProperty("bookings")[0].GetProperty("id").GetGuid();

        using var update = await _client.PutAsJsonAsync($"{assignmentUrl}/bookings/{bookingId}",
            Report(id, "Bea", -1m));
        await AssertValidationErrorAsync(update, "orderedHours");

        var stored = await _client.GetFromJsonAsync<JsonElement>(assignmentUrl);
        Assert.AreEqual("Ada", stored.GetProperty("bookings")[0].GetProperty("consultantName").GetString());
        AssertHours(stored, 12m, 0m);
    }

    [TestMethod]
    public async Task SameConsultantCanReportOnTwoCoursesOnTheSameDay()
    {
        var id = await CreateAssignmentAsync("Skoluppdrag");
        var courseId = await AddCourseAsync(id, "Fortsättningskurs", 10m);
        var otherId = await CreateAssignmentAsync("Annat uppdrag");
        var url = $"{AssignmentsUrl}/{id}/bookings";

        using var missingCourse = await _client.PostAsJsonAsync(url, new { consultantName = "Liv", orderedHours = 8m });
        await AssertValidationErrorAsync(missingCourse, "courseId");
        using var missingDate = await _client.PostAsJsonAsync(url,
            new { consultantName = "Liv", orderedHours = 8m, courseId });
        await AssertValidationErrorAsync(missingDate, "workDate");
        using var wrongCourse = await _client.PostAsJsonAsync(url, Report(otherId, "Liv", 8m));
        await AssertNotFoundAsync(wrongCourse);

        using var first = await _client.PostAsJsonAsync(url, Report(id, "Liv", 8.25m));
        AssertHours(await ReadAssignmentAsync(first, HttpStatusCode.OK), 8.25m, 0m);
        using var second = await _client.PostAsJsonAsync(url,
            new { consultantName = "Liv", orderedHours = 10.50m, courseId, workDate = "2026-12-14" });

        var assignment = await ReadAssignmentAsync(second, HttpStatusCode.OK);
        AssertHours(assignment, 18.75m, 0m);
        Assert.AreEqual(2, assignment.GetProperty("bookings").GetArrayLength());
        var courses = assignment.GetProperty("courses");
        Assert.AreEqual(2, courses.GetArrayLength());
        Assert.AreEqual(8.25m, courses[1].GetProperty("orderedHours").GetDecimal());
        Assert.AreEqual(10.50m, courses[0].GetProperty("orderedHours").GetDecimal());
        Assert.AreEqual(0.50m, courses[0].GetProperty("exceededHours").GetDecimal());
    }

    [TestMethod]
    public async Task ReallocatingLegacyHoursPreservesTheRowAndTheTotal()
    {
        var id = await CreateAssignmentAsync("Skoluppdrag");
        var bookingId = Guid.NewGuid();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Courses.Add(new Course { Id = id, AssignmentId = id, IsUnallocated = true, Name = "Ej kursfördelat" });
            db.ConsultantBookings.Add(new ConsultantBooking
            {
                Id = bookingId, CourseId = id, ConsultantName = "Liv", OrderedHours = 12.75m
            });
            await db.SaveChangesAsync();
        }

        using var update = await _client.PutAsJsonAsync($"{AssignmentsUrl}/{id}/bookings/{bookingId}",
            new { consultantName = "Liv", orderedHours = 12.75m, courseId = _courses[id] });
        var assignment = await ReadAssignmentAsync(update, HttpStatusCode.OK);
        AssertHours(assignment, 12.75m, 0m);
        var bookings = assignment.GetProperty("bookings");
        Assert.AreEqual(1, bookings.GetArrayLength());
        Assert.AreEqual(bookingId, bookings[0].GetProperty("id").GetGuid());
        Assert.AreEqual(_courses[id], bookings[0].GetProperty("courseId").GetGuid());
        Assert.AreEqual(JsonValueKind.Null, bookings[0].GetProperty("workDate").ValueKind);
        Assert.AreEqual(12.75m, assignment.GetProperty("courses")[0].GetProperty("orderedHours").GetDecimal());
    }

    private object Report(Guid assignmentId, string consultantName, decimal orderedHours) =>
        new { consultantName, orderedHours, courseId = _courses[assignmentId], workDate = "2026-12-14" };

    private async Task<Guid> AddCourseAsync(Guid id, string name, decimal soldHours = 100m)
    {
        using var response = await _client.PostAsJsonAsync($"{AssignmentsUrl}/{id}/courses",
            new { name, soldHours, contractAmountSek = 1000m });
        var assignment = await ReadAssignmentAsync(response, HttpStatusCode.OK);
        return assignment.GetProperty("courses").EnumerateArray()
            .Single(course => course.GetProperty("name").GetString() == name).GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateAssignmentAsync(string name)
    {
        using var response = await _client.PostAsJsonAsync(AssignmentsUrl,
            new { name, customer = "Kund", soldHours = 100m, contractAmountSek = 0m });
        var assignment = await ReadAssignmentAsync(response, HttpStatusCode.Created);
        var id = assignment.GetProperty("id").GetGuid();
        _courses[id] = await AddCourseAsync(id, "Grundkurs");
        return id;
    }

    private static async Task<JsonElement> ReadAssignmentAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.AreEqual(status, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static void AssertHours(JsonElement assignment, decimal orderedHours, decimal exceededHours)
    {
        Assert.AreEqual(orderedHours, assignment.GetProperty("orderedHours").GetDecimal());
        Assert.AreEqual(exceededHours, assignment.GetProperty("exceededHours").GetDecimal());
        Assert.AreEqual(exceededHours > 0m, assignment.GetProperty("isOverbooked").GetBoolean());
    }

    private static async Task AssertNotFoundAsync(HttpResponseMessage response)
    {
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(404, problem.GetProperty("status").GetInt32());
    }

    private static async Task AssertValidationErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var errors = problem.GetProperty("errors");
        Assert.IsTrue(errors.EnumerateObject().Any(error =>
            error.Name.Equals(field, StringComparison.OrdinalIgnoreCase) && error.Value.GetArrayLength() > 0),
            $"Expected a validation error for {field}. Received {errors}.");
    }

    private sealed class AssignmentApiFactory(SqliteConnection connection) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Database:MigrateOnStartup", "false");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
            });
        }
    }
}
