namespace ViscaCamLink.Converters;

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

// Tells whether a single-line TextBlock has to cut its text short.
// Values: the text, the width the TextBlock is actually rendered at, and the TextBlock itself (for its font settings).
public class TextTrimmedConverter : IMultiValueConverter
{
    // Ignores sub-pixel rounding differences between the layout and the measured text width.
    private const double Tolerance = 1.0;

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 3 ||
            values[0] is not string text ||
            values[1] is not double renderedWidth ||
            values[2] is not TextBlock textBlock)
        {
            return false;
        }

        var formattedText = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            textBlock.FlowDirection,
            new Typeface(textBlock.FontFamily, textBlock.FontStyle, textBlock.FontWeight, textBlock.FontStretch),
            textBlock.FontSize,
            textBlock.Foreground ?? Brushes.Black,
            VisualTreeHelper.GetDpi(textBlock).PixelsPerDip);

        return formattedText.WidthIncludingTrailingWhitespace > renderedWidth + Tolerance;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
