using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WeatherApp.Converters
{
    /// <summary>
    /// bool → Visibility. true → Visible, false → Collapsed.
    /// (см. Глава 9, раздел 3.1)
    /// </summary>
    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool b && b) return Visibility.Visible;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => DependencyProperty.UnsetValue;
    }

    /// <summary>
    /// Обратная версия: false → Visible, true → Collapsed.
    /// Удобна, чтобы прятать контент, пока IsLoading == true.
    /// </summary>
    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool b && !b) return Visibility.Visible;
            return Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => DependencyProperty.UnsetValue;
    }

    /// <summary>
    /// Заглушка-конвертер для иконок (на случай, если иконка пустая —
    /// показываем "❓"). Сейчас иконка готовится прямо в Model'и
    /// через WeatherCodeMapper, поэтому здесь просто проверка на null.
    /// </summary>
    public class WeatherIconConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value as string ?? "❓";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => DependencyProperty.UnsetValue;
    }
}
