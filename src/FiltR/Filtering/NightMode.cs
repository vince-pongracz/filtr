namespace FiltR.Filtering;

/// <summary>
/// Tracks whether the night screen mode is on and applies the matching filter.
/// </summary>
internal sealed class NightMode(IScreenFilter filter)
{
    public bool IsOn { get; private set; }

    // Represents a method handling the change invoked on Toggle() to notify subscribers that the night mode state has changed.
    public event EventHandler? ChangedEvent;

    // Raised when Windows refuses the colour effect; the state stays unchanged.
    public event EventHandler? ApplyFailedEvent;

    public void Toggle()
    {
        var turnOn = !IsOn;
        if (!filter.TryApply(turnOn ? ColourMatrices.Greyscale : ColourMatrices.Identity))
        {
            ApplyFailedEvent?.Invoke(this, EventArgs.Empty);
            return;
        }

        IsOn = turnOn;
        ChangedEvent?.Invoke(this, EventArgs.Empty);
    }
}
