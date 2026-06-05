using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using WeatherApp.Models;

namespace WeatherApp.Services
{
    /// <summary>
    /// Результат, который сервис возвращает во ViewModel:
    /// сразу и текущая погода, и прогноз, и почасовые точки для графика.
    /// </summary>
    public class WeatherSnapshot
    {
        public CurrentWeather Current { get; set; } = new();
        public List<DailyForecast> Daily { get; set; } = new();
        public List<HourlyPoint> Hourly { get; set; } = new();
    }

    /// <summary>
    /// Сервис работы с погодным API Open-Meteo.
    /// Использует HttpClient и System.Text.Json — как требует ЛР.
    ///
    /// Open-Meteo выбран потому, что он бесплатный и не требует ключа,
    /// что упрощает запуск приложения для проверки.
    ///
    /// Все методы — async (см. Главу 6, раздел 3 методички).
    /// </summary>
    public class WeatherService
    {
        // HttpClient — тяжёлый объект, его рекомендуется создавать один раз
        // на всё приложение. См. документацию .NET (HttpClientFactory).
        private static readonly HttpClient _http = new();

        private const string ForecastUrl =
            "https://api.open-meteo.com/v1/forecast";
        private const string GeocodingUrl =
            "https://geocoding-api.open-meteo.com/v1/search";

        /// <summary>
        /// Ищет город по названию и возвращает координаты.
        /// </summary>
        public async Task<City?> GeocodeAsync(string cityName)
        {
            if (string.IsNullOrWhiteSpace(cityName))
                return null;

            var url = $"{GeocodingUrl}?name={Uri.EscapeDataString(cityName)}&count=1&language=ru&format=json";

            try
            {
                var response = await _http.GetFromJsonAsync<GeocodingResponse>(url);
                if (response?.Results == null || response.Results.Count == 0)
                    return null;

                var r = response.Results[0];
                return new City
                {
                    Name      = r.Name,
                    Country   = r.Country,
                    Latitude  = r.Latitude,
                    Longitude = r.Longitude
                };
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Не удалось найти город \"{cityName}\": {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Загружает текущую погоду, прогноз на 7 дней и почасовые
        /// данные на сутки для построения графика.
        /// </summary>
        public async Task<WeatherSnapshot> GetWeatherAsync(City city)
        {
            // Формируем URL запроса со всеми нужными параметрами.
            // current — текущие значения, daily — прогноз по дням,
            // hourly — почасовая температура (нужна для графика).
            var lat = city.Latitude.ToString(CultureInfo.InvariantCulture);
            var lon = city.Longitude.ToString(CultureInfo.InvariantCulture);

            var url =
                $"{ForecastUrl}?latitude={lat}&longitude={lon}" +
                "&current=temperature_2m,relative_humidity_2m,wind_speed_10m," +
                "surface_pressure,weather_code,is_day" +
                "&hourly=temperature_2m" +
                "&daily=temperature_2m_max,temperature_2m_min,weather_code" +
                "&wind_speed_unit=ms" +
                "&timezone=auto" +
                "&forecast_days=7";

            try
            {
                // Получаем сырую строку JSON и десериализуем её.
                // Можно было бы использовать GetFromJsonAsync, но так нагляднее.
                var json = await _http.GetStringAsync(url);

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                var dto = JsonSerializer.Deserialize<OpenMeteoResponse>(json, options)
                          ?? throw new InvalidOperationException("Пустой ответ API");

                return BuildSnapshot(dto);
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException(
                    $"Ошибка сети при запросе погоды: {ex.Message}", ex);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException(
                    $"Ошибка разбора JSON: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Преобразует "сырой" DTO в удобные для UI модели.
        /// </summary>
        private static WeatherSnapshot BuildSnapshot(OpenMeteoResponse dto)
        {
            var result = new WeatherSnapshot();

            // ---- Текущая погода ----
            if (dto.Current != null)
            {
                var isDay = dto.Current.IsDay == 1;
                result.Current = new CurrentWeather
                {
                    Temperature = dto.Current.Temperature,
                    Humidity    = dto.Current.Humidity,
                    WindSpeed   = dto.Current.WindSpeed,
                    Pressure    = dto.Current.Pressure,
                    Description = WeatherCodeMapper.GetDescription(dto.Current.WeatherCode),
                    Icon        = WeatherCodeMapper.GetIcon(dto.Current.WeatherCode, isDay)
                };
            }

            // ---- Прогноз по дням ----
            if (dto.Daily != null)
            {
                for (int i = 0; i < dto.Daily.Time.Count; i++)
                {
                    if (!DateTime.TryParse(dto.Daily.Time[i],
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                        continue;

                    var code = i < dto.Daily.WeatherCode.Count
                        ? dto.Daily.WeatherCode[i] : 0;

                    result.Daily.Add(new DailyForecast
                    {
                        Date            = date,
                        TemperatureMin  = dto.Daily.TemperatureMin[i],
                        TemperatureMax  = dto.Daily.TemperatureMax[i],
                        Description     = WeatherCodeMapper.GetDescription(code),
                        Icon            = WeatherCodeMapper.GetIcon(code, true)
                    });
                }
            }

            // ---- Почасовые точки на следующие 24 часа (для графика) ----
            if (dto.Hourly != null)
            {
                var now = DateTime.Now;
                for (int i = 0; i < dto.Hourly.Time.Count; i++)
                {
                    if (!DateTime.TryParse(dto.Hourly.Time[i],
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
                        continue;

                    // Берём только следующие 24 часа от текущего момента.
                    if (t < now.AddHours(-1)) continue;
                    if (t > now.AddHours(24)) break;

                    result.Hourly.Add(new HourlyPoint
                    {
                        Time = t,
                        Temperature = dto.Hourly.Temperature[i]
                    });
                }
            }

            return result;
        }
    }
}
