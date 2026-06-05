using System;

namespace WeatherApp.Models
{
    /// <summary>
    /// Описание города. Используется для переключения между несколькими городами.
    /// Содержит и название, и координаты — координаты сохраняются после первого
    /// запроса в геокодинг, чтобы не делать его повторно.
    /// </summary>
    public class City
    {
        public string Name { get; set; } = string.Empty;
        public string? Country { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public string DisplayName => string.IsNullOrEmpty(Country)
            ? Name
            : $"{Name}, {Country}";

        public override string ToString() => DisplayName;
    }

    /// <summary>
    /// "Подготовленная" модель текущей погоды, удобная для привязки в XAML.
    /// </summary>
    public class CurrentWeather
    {
        public double Temperature { get; set; }
        public int Humidity { get; set; }
        public double WindSpeed { get; set; }
        public double Pressure { get; set; }
        public string Description { get; set; } = string.Empty;
        /// <summary>Эмодзи-иконка погодного состояния (см. WeatherIconConverter).</summary>
        public string Icon { get; set; } = "❓";

        public string TemperatureDisplay => $"{Math.Round(Temperature)}°";
        public string HumidityDisplay    => $"{Humidity}%";
        public string WindDisplay        => $"{WindSpeed:F1} м/с";
        public string PressureDisplay    => $"{Math.Round(Pressure)} гПа";
    }

    /// <summary>
    /// Один день прогноза для отображения в списке.
    /// </summary>
    public class DailyForecast
    {
        public DateTime Date { get; set; }
        public double TemperatureMin { get; set; }
        public double TemperatureMax { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = "❓";

        public string DayName => Date.ToString("dddd", new System.Globalization.CultureInfo("ru-RU"));
        public string DateDisplay => Date.ToString("dd MMM", new System.Globalization.CultureInfo("ru-RU"));
        public string TempRangeDisplay => $"{Math.Round(TemperatureMin)}° / {Math.Round(TemperatureMax)}°";
    }

    /// <summary>
    /// Одна точка для графика температуры (час + значение).
    /// </summary>
    public class HourlyPoint
    {
        public DateTime Time { get; set; }
        public double Temperature { get; set; }
    }
}
