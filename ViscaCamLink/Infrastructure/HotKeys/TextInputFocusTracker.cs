namespace ViscaCamLink.Infrastructure.HotKeys;

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

// Tracks whether an editable text control has keyboard focus anywhere in the app,
// including dialogs, so hotkeys can stand aside while the user types.
internal static class TextInputFocusTracker
{
    private static bool _isTextInputFocused;

    static TextInputFocusTracker()
    {
        EventManager.RegisterClassHandler(
            typeof(UIElement),
            UIElement.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnKeyboardFocusChanged),
            handledEventsToo: true);

        EventManager.RegisterClassHandler(
            typeof(UIElement),
            UIElement.LostKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(OnKeyboardFocusChanged),
            handledEventsToo: true);
    }

    public static event EventHandler? IsTextInputFocusedChanged;

    public static bool IsTextInputFocused => _isTextInputFocused;

    private static void OnKeyboardFocusChanged(object sender, KeyboardFocusChangedEventArgs eventArgs)
    {
        // NewFocus is the element that will hold focus after this event, so the result is the same
        // no matter which element on the route raised it. It is null when focus leaves the app's windows.
        var isTextInputFocused = eventArgs.NewFocus is TextBoxBase or PasswordBox;

        if (isTextInputFocused == _isTextInputFocused)
        {
            return;
        }

        _isTextInputFocused = isTextInputFocused;

        IsTextInputFocusedChanged?.Invoke(null, EventArgs.Empty);
    }
}
