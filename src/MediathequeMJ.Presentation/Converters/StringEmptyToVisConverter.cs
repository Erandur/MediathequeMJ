using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MediathequeMJ.Presentation.Converters;

/// <summary>Masque l'élément lorsque le texte est vide.</summary>
public class StringEmptyToVisConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
