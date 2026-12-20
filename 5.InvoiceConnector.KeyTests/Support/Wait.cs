using System.Diagnostics;

namespace InvoiceConnector.KeyTests.Support;

/// <summary>Lets tests wait for other threads, without hanging forever if something is broken.</summary>
public static class Wait
{
    // No limit while debugging: the clock keeps running while you are stopped at a breakpoint.
    public static TimeSpan Limit => Debugger.IsAttached ? Timeout.InfiniteTimeSpan : TimeSpan.FromSeconds(20);

    public static void Until(Func<bool> condition) => Assert.True(SpinWait.SpinUntil(condition, Limit), "Timed out.");
}
