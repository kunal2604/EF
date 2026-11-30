namespace EmployeeManagement.Events.Interfaces;

public interface IEmployeeEvents
{
    /// <summary>Raised after a new employee has been saved. Outside code can only use += and -=.</summary>
    event EventHandler<EmployeeCreatedEventArgs>? EmployeeCreated;

    /// <summary>
    /// Needed because only the class that declares an event can invoke it,
    /// so the publisher has to offer a method for raising it.
    /// </summary>
    void RaiseEmployeeCreated(object sender, EmployeeCreatedEventArgs args);
}
