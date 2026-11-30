namespace EmployeeManagement.Events;

/// <summary>
/// The data sent to subscribers when an employee has been created. The properties are read-only
/// because every subscriber receives the same object, so one must not be able to change what the next sees.
/// </summary>
public sealed class EmployeeCreatedEventArgs(int employeeId, string name, string email, int departmentId) : EventArgs
{
    public int EmployeeId { get; } = employeeId;
    public string Name { get; } = name;
    public string Email { get; } = email;
    public int DepartmentId { get; } = departmentId;
}
