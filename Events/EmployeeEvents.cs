using EmployeeManagement.Events.Interfaces;

namespace EmployeeManagement.Events;

/// <summary>
/// The publisher. It is registered as a singleton so that a subscription made once at startup
/// still exists when a later request (with its own scoped EmployeeService) raises the event.
/// </summary>
public sealed class EmployeeEvents(ILogger<EmployeeEvents> logger) : IEmployeeEvents
{
    public event EventHandler<EmployeeCreatedEventArgs>? EmployeeCreated;

    public void RaiseEmployeeCreated(object sender, EmployeeCreatedEventArgs args)
    {
        // Copy first: another thread may unsubscribe between the null check and the calls.
        var subscribers = EmployeeCreated;
        if (subscribers is null)
            return;

        // A plain subscribers.Invoke(...) stops at the first handler that throws, and the exception
        // reaches the caller. Here the employee is already saved, so a failing subscriber must not
        // turn the request into an error or stop the other subscribers: call them one at a time.
        foreach (var subscriber in subscribers.GetInvocationList().Cast<EventHandler<EmployeeCreatedEventArgs>>())
        {
            try
            {
                subscriber(sender, args);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An EmployeeCreated subscriber failed for employee {EmployeeId}.", args.EmployeeId);
            }
        }
    }
}
