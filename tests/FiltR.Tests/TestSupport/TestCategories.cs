namespace FiltR.Tests.TestSupport;

// NOTE VP 2026.11.17.: Constant strings rather than an enum: [TestCategory] takes a string,
// and attribute arguments must be compile-time constants.
internal static class TestCategories
{
    /// <summary>
    /// Unit tests: fast, isolated, no side effects, no external dependencies, no visible changes.
    /// </summary>
    public const string Unit = "Unit";
    
    /// <summary>Uses real, system-wide Windows state (screen effect, global hotkeys) without visible changes.</summary>
    public const string Integration = "Integration";

    /// <summary>Runs the real app and turns the screen grey for a moment.</summary>
    public const string EndToEnd = "EndToEnd";
}
