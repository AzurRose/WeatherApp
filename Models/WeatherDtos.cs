using System.Text.Json.Serialization;

namespace WeatherApp.Models
{
    // ====================================================================
    // DTO (Data Transfer Objects) — классы, в которые десериализуется JSON
    // от API Open-Meteo (https://open-meteo.com/). Используется
    // System.Text.Json с атрибутами JsonPropertyName, чтобы C#-имена
    // оставались в PascalCase, а JSON-имена в snake_case.
    // ====================================================================

    /// <summary>Корневой ответ от Open-Meteo Forecast API.</summary>
    public class OpenMeteoResponse
    {
        [JsonPropertyName("current")]
        public CurrentDto? Current { get; set; }

        [JsonPropertyName("hourly")]
        public HourlyDto? Hourly { get; set; }

        [JsonPropertyName("daily")]
        public DailyDto? Daily { get; set; }
    }

    /// <summary>Блок "current" — текущая погода.</summary>
    public class CurrentDto
    {
        [JsonPropertyName("time")]
        public string? Time { get; set; }

        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public int Humidity { get; set; }

        [JsonPropertyName("wind_speed_10m")]
        public double WindSpeed { get; set; }

        [JsonPropertyName("surface_pressure")]
        public double Pressure { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }

        [JsonPropertyName("is_day")]
        public int IsDay { get; set; }
    }

    /// <summary>Блок "hourly" — почасовой прогноз (для графика).</summary>
    public class HourlyDto
    {
        [JsonPropertyName("time")]
        public List<string> Time { get; set; } = new();

        [JsonPropertyName("temperature_2m")]
        public List<double> Temperature { get; set; } = new();
    }

    /// <summary>Блок "daily" — прогноз по дням.</summary>
    public class DailyDto
    {
        [JsonPropertyName("time")]
        public List<string> Time { get; set; } = new();

        [JsonPropertyName("temperature_2m_max")]
        public List<double> TemperatureMax { get; set; } = new();

        [JsonPropertyName("temperature_2m_min")]
        public List<double> TemperatureMin { get; set; } = new();

        [JsonPropertyName("weather_code")]
        public List<int> WeatherCode { get; set; } = new();
    }

    // ====================================================================
    // DTO для геокодинг-API (поиск координат по названию города).
    // Open-Meteo Geocoding API: https://geocoding-api.open-meteo.com
    // ====================================================================

    public class GeocodingResponse
    {
        [JsonPropertyName("results")]
        public List<GeocodingResult>? Results { get; set; }
    }

    public class GeocodingResult
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("country")]
        public string? Country { get; set; }

        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }
    }
}
