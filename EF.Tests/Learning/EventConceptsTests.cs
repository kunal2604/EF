namespace EF.Tests.Learning;

/// <summary>
/// Small examples of C# events, for study. The real use in this app is
/// EmployeeEvents.EmployeeCreated (see the Events folder).
/// </summary>
public class EventConceptsTests
{
    private sealed class Button
    {
        // Without the word "event" this would be a public delegate field that anyone could
        // invoke or overwrite with "=". With it, outside code can only use += and -=.
        public event EventHandler? Clicked;

        public void Click() => Clicked?.Invoke(this, EventArgs.Empty);
    }

    [Fact]
    public void The_publisher_raises_and_each_subscriber_reacts()
    {
        var button = new Button();
        var log = new List<string>();
        button.Clicked += (_, _) => log.Add("save");
        button.Clicked += (_, _) => log.Add("audit");

        button.Click();

        Assert.Equal(["save", "audit"], log);
        // button.Clicked = null;                     // does not compile outside Button
        // button.Clicked(button, EventArgs.Empty);   // does not compile outside Button
    }

    [Fact]
    public void Raising_an_event_nobody_subscribed_to_is_safe_with_null_conditional_invoke()
    {
        var exception = Record.Exception(() => new Button().Click());

        Assert.Null(exception);
    }

    [Fact]
    public void Removing_a_new_lambda_does_not_remove_the_one_that_was_added()
    {
        var button = new Button();
        var count = 0;
        button.Clicked += (_, _) => count++;
        button.Clicked -= (_, _) => count++; // looks the same, but is a different delegate

        button.Click();

        Assert.Equal(1, count); // keep a reference (or use a method) if you need to unsubscribe
    }

    [Fact]
    public void With_a_plain_invoke_one_failing_subscriber_stops_the_rest()
    {
        var button = new Button();
        var reachedSecond = false;
        button.Clicked += (_, _) => throw new InvalidOperationException();
        button.Clicked += (_, _) => reachedSecond = true;

        Assert.Throws<InvalidOperationException>(button.Click);
        Assert.False(reachedSecond); // EmployeeEvents avoids this by calling subscribers one by one
    }

    [Fact]
    public void Subscribers_run_synchronously_on_the_publishers_thread()
    {
        var button = new Button();
        var publisherThread = Environment.CurrentManagedThreadId;
        int? subscriberThread = null;
        button.Clicked += (_, _) => subscriberThread = Environment.CurrentManagedThreadId;

        button.Click();

        Assert.Equal(publisherThread, subscriberThread); // already done when Click returns
    }
}
