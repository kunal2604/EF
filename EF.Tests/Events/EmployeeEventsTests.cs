using EmployeeManagement.Events;
using Microsoft.Extensions.Logging;

namespace EF.Tests.Events;

public class EmployeeEventsTests
{
    private readonly RecordingLoggerProvider _logs = new();
    private readonly LoggerFactory _loggerFactory;
    private readonly EmployeeEvents _sut;
    private readonly EmployeeCreatedEventArgs _args = new(7, "Asha", "asha@test.com", 3);

    public EmployeeEventsTests()
    {
        _loggerFactory = new LoggerFactory([_logs]);
        _sut = new EmployeeEvents(new Logger<EmployeeEvents>(_loggerFactory));
    }

    [Fact]
    public void Raising_without_subscribers_does_nothing()
    {
        _sut.RaiseEmployeeCreated(this, _args);

        Assert.Empty(_logs.Entries);
    }

    [Fact]
    public void Every_subscriber_receives_the_sender_and_args_in_subscription_order()
    {
        var calls = new List<(string Who, object? Sender, EmployeeCreatedEventArgs Args)>();
        _sut.EmployeeCreated += (sender, e) => calls.Add(("first", sender, e));
        _sut.EmployeeCreated += (sender, e) => calls.Add(("second", sender, e));

        _sut.RaiseEmployeeCreated(this, _args);

        Assert.Equal(["first", "second"], calls.Select(c => c.Who));
        Assert.All(calls, c => Assert.Same(this, c.Sender));
        Assert.All(calls, c => Assert.Same(_args, c.Args));
    }

    [Fact]
    public void An_unsubscribed_handler_is_not_called()
    {
        var count = 0;
        void Handler(object? sender, EmployeeCreatedEventArgs e) => count++;

        _sut.EmployeeCreated += Handler;
        _sut.RaiseEmployeeCreated(this, _args);
        _sut.EmployeeCreated -= Handler;
        _sut.RaiseEmployeeCreated(this, _args);

        Assert.Equal(1, count);
    }

    [Fact]
    public void A_failing_subscriber_is_logged_and_does_not_stop_the_others()
    {
        var reachedSecond = false;
        _sut.EmployeeCreated += (_, _) => throw new InvalidOperationException("mail server down");
        _sut.EmployeeCreated += (_, _) => reachedSecond = true;

        _sut.RaiseEmployeeCreated(this, _args); // must not throw

        Assert.True(reachedSecond);
        var entry = Assert.Single(_logs.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal("mail server down", entry.Exception?.Message);
        Assert.Contains("employee 7", entry.Message);
    }

    [Fact]
    public async Task The_logger_subscribes_on_start_and_unsubscribes_on_stop_without_logging_personal_data()
    {
        var subscriber = new EmployeeCreatedLogger(_sut, new Logger<EmployeeCreatedLogger>(_loggerFactory));

        await subscriber.StartAsync(CancellationToken.None);
        _sut.RaiseEmployeeCreated(this, _args);
        await subscriber.StopAsync(CancellationToken.None);
        _sut.RaiseEmployeeCreated(this, _args);

        var entry = Assert.Single(_logs.Entries);
        Assert.Equal("Employee 7 was created in department 3.", entry.Message);
    }
}
