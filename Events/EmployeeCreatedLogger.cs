using EmployeeManagement.Events.Interfaces;

namespace EmployeeManagement.Events;

/// <summary>
/// A subscriber: writes a log line for every new employee. It is a hosted service so that the app
/// subscribes it at startup and unsubscribes it at shutdown.
/// </summary>
public sealed class EmployeeCreatedLogger(IEmployeeEvents events, ILogger<EmployeeCreatedLogger> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        events.EmployeeCreated += OnEmployeeCreated;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        // The publisher holds a reference to every subscriber; without -= it could never be garbage collected.
        events.EmployeeCreated -= OnEmployeeCreated;
        return Task.CompletedTask;
    }

    // Runs on the request's thread before the response is sent, so it has to stay quick.
    private void OnEmployeeCreated(object? sender, EmployeeCreatedEventArgs e) =>
        // Only ids are logged: names and email addresses are personal data.
        logger.LogInformation("Employee {EmployeeId} was created in department {DepartmentId}.",
            e.EmployeeId, e.DepartmentId);
}
