namespace ViscaCamLink.Infrastructure;

/// <summary>
/// Central, hard-coded feature switches. Changing a value here affects the whole application.
/// </summary>
public static class FeatureFlags
{
    /// <summary>
    /// Enables the compact view (minimize opens a small window). When <c>false</c>, the compact view
    /// is disabled everywhere: minimizing behaves as usual, the option is hidden in the options dialog,
    /// and a stored <c>UseCompactView</c> setting has no effect (the stored value is kept untouched).
    /// </summary>
    public const bool CompactViewFeatureEnabled = false;
}
