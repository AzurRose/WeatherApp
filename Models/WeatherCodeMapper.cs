namespace WeatherApp.Models
{
    /// <summary>
    /// Open-Meteo возвращает погодные явления в виде кода WMO (числа от 0 до 99).
    /// Здесь мы превращаем код в текстовое описание и эмодзи-иконку.
    /// Полная таблица: https://open-meteo.com/en/docs (раздел "Weather variable documentation")
    /// </summary>
    public static class WeatherCodeMapper
    {
        public record WeatherInfo(string Description, string IconDay, string IconNight);

        public static WeatherInfo Map(int code) => code switch
        {
            0           => new("Ясно",                       "☀️", "🌙"),
            1           => new("В основном ясно",            "🌤️", "🌙"),
            2           => new("Переменная облачность",      "⛅",  "☁️"),
            3           => new("Пасмурно",                   "☁️", "☁️"),
            45 or 48    => new("Туман",                      "🌫️", "🌫️"),
            51 or 53 or 55 => new("Морось",                  "🌦️", "🌦️"),
            56 or 57    => new("Ледяная морось",             "🌧️", "🌧️"),
            61          => new("Слабый дождь",               "🌦️", "🌧️"),
            63          => new("Дождь",                      "🌧️", "🌧️"),
            65          => new("Сильный дождь",              "🌧️", "🌧️"),
            66 or 67    => new("Ледяной дождь",              "🌧️", "🌧️"),
            71          => new("Слабый снег",                "🌨️", "🌨️"),
            73          => new("Снег",                       "🌨️", "🌨️"),
            75          => new("Сильный снег",               "❄️", "❄️"),
            77          => new("Снежные зёрна",              "🌨️", "🌨️"),
            80 or 81 or 82 => new("Ливень",                  "🌧️", "🌧️"),
            85 or 86    => new("Снегопад",                   "🌨️", "🌨️"),
            95          => new("Гроза",                      "⛈️", "⛈️"),
            96 or 99    => new("Гроза с градом",             "⛈️", "⛈️"),
            _           => new("Неизвестно",                 "❓", "❓"),
        };

        public static string GetIcon(int code, bool isDay = true)
        {
            var info = Map(code);
            return isDay ? info.IconDay : info.IconNight;
        }

        public static string GetDescription(int code) => Map(code).Description;
    }
}
