namespace ViscaCamLink.Converters;

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

// True unless the window is minimized. Keeps the main window's popups closed while the compact view replaces it.
[ValueConversion(typeof(WindowState), typeof(bool))]
public class NotMinimizedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is not WindowState windowState || windowState != WindowState.Minimized;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
