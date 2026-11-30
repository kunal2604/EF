using EmployeeManagement.Data;
using EmployeeManagement.Events;
using EmployeeManagement.Events.Interfaces;
using EmployeeManagement.Exceptions;
using EmployeeManagement.Repositories;
using EmployeeManagement.Repositories.AdoNet;
using EmployeeManagement.Repositories.AdoNet.Interfaces;
using EmployeeManagement.Repositories.Interfaces;
using EmployeeManagement.Services;
using EmployeeManagement.Services.Interfaces;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add Controllers
builder.Services.AddControllers();

// Global error handling (RFC 7807 problem details)
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// OpenAPI document generation (the Swagger UI is added below, Development only)
builder.Services.AddOpenApi();

// Configure PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. " +
        "In development run: dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<value>\" " +
        "(see the Setup section of README.md). In other environments set the " +
        "ConnectionStrings__DefaultConnection environment variable.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Health checks: "can the app reach its database?" (used by /health)
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

// Register repositories
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<ISkillRepository, SkillRepository>();
builder.Services.AddScoped<IEmployeeSkillRepository, EmployeeSkillRepository>();
builder.Services.AddScoped<IEmployeeAdoRepository, EmployeeAdoRepository>();

// Register services
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IEmployeeSkillService, EmployeeSkillService>();
builder.Services.AddScoped<ISkillService, SkillService>();
builder.Services.AddScoped<IEmployeeAdoService, EmployeeAdoService>();

// Events: one publisher for the whole app, and the subscribers that are attached at startup
builder.Services.AddSingleton<IEmployeeEvents, EmployeeEvents>();
builder.Services.AddHostedService<EmployeeCreatedLogger>();

var app = builder.Build();

// Optional: create/upgrade the database schema at startup. Off by default; docker-compose turns it on
// (Database__MigrateOnStartup=true) because a fresh container starts with an empty database.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Serves the OpenAPI document at /openapi/v1.json
    app.MapOpenApi();

    // Swagger UI at /swagger, reading that document
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Employee Management API v1");
        options.RoutePrefix = "swagger";
    });
}

app.MapControllers();

// /health/live : the process is up and answering (no dependencies, so it only fails if the app is dead).
// /health      : also checks the database; 200 "Healthy" or 503 "Unhealthy". No details are exposed.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health");

app.Run();

// Lets the test project use WebApplicationFactory<Program>.
public partial class Program;
