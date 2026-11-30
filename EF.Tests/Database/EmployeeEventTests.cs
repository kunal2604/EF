using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EmployeeManagement.Events;
using EmployeeManagement.Events.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EF.Tests.Database;

/// <summary>The EmployeeCreated event in the real app: real DI registrations, service and database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Database")]
public class EmployeeEventTests(PostgresFixture db) : DatabaseTestBase(db)
{
    private static Task<HttpResponseMessage> Post(HttpClient client, int departmentId, string email = "asha@test.com") =>
        client.PostAsJsonAsync("/api/employees",
            new { name = "Asha", email, salary = 50000, joiningDate = "2024-01-15", departmentId });

    [Fact]
    public async Task Creating_an_employee_raises_the_event_once_with_the_database_id()
    {
        var department = await SeedDepartmentAsync();
        var events = Db.Api.Services.GetRequiredService<IEmployeeEvents>();
        var received = new List<EmployeeCreatedEventArgs>();
        void Handler(object? sender, EmployeeCreatedEventArgs e) => received.Add(e);

        events.EmployeeCreated += Handler;
        try
        {
            var client = Db.Api.CreateClient();
            var created = await Post(client, department.Id);
            var duplicate = await Post(client, department.Id); // rejected, so no second event

            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
            var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
            var e = Assert.Single(received);
            Assert.Equal(id, e.EmployeeId);
            Assert.Equal(department.Id, e.DepartmentId);
        }
        finally
        {
            events.EmployeeCreated -= Handler; // the app is shared by all database tests
        }
    }

    [Fact]
    public async Task The_app_subscribes_the_logger_and_a_failing_subscriber_does_not_fail_the_request()
    {
        var department = await SeedDepartmentAsync();
        var logs = new RecordingLoggerProvider();
        // A separate app instance, so the extra log provider and subscriber don't leak into other tests.
        await using var app = Db.Api.WithWebHostBuilder(builder =>
            builder.ConfigureLogging(logging => logging.AddProvider(logs)));
        var client = app.CreateClient();
        app.Services.GetRequiredService<IEmployeeEvents>().EmployeeCreated +=
            (_, _) => throw new InvalidOperationException("subscriber failed");

        var response = await Post(client, department.Id);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Contains(logs.Entries, l => l.Message.EndsWith($"was created in department {department.Id}."));
        Assert.Contains(logs.Entries, l => l.Level == LogLevel.Error && l.Exception?.Message == "subscriber failed");
    }
}
