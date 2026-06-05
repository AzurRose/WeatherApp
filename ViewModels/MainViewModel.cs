using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using WeatherApp.Commands;
using WeatherApp.Models;
using WeatherApp.Services;

namespace WeatherApp.ViewModels
{
    /// <summary>
    /// Главная ViewModel приложения. Содержит:
    ///   • список городов и текущий выбранный;
    ///   • текущую погоду, прогноз, точки графика;
    ///   • флаги IsLoading/HasError для индикации состояний;
    ///   • команды поиска города и ручного обновления;
    ///   • таймер автоматического обновления данных.
    ///
    /// Архитектура соответствует MVVM (см. Глава 9 методички):
    /// View привязывается к этим свойствам через DataContext.
    /// </summary>
    public class MainViewModel : ViewModelBase
    {
        private readonly WeatherService _weather = new();
        private readonly DispatcherTimer _refreshTimer;

        // ============= Состояние =============

        private string _cityInput = string.Empty;
        public string CityInput
        {
            get => _cityInput;
            set => SetField(ref _cityInput, value);
        }

        private City? _selectedCity;
        public City? SelectedCity
        {
            get => _selectedCity;
            set
            {
                if (SetField(ref _selectedCity, value) && value != null)
                {
                    // При смене города сразу подгружаем для него погоду.
                    _ = LoadWeatherAsync(value);
                }
            }
        }

        private CurrentWeather? _current;
        public CurrentWeather? Current
        {
            get => _current;
            set => SetField(ref _current, value);
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetField(ref _isLoading, value);
        }

        private string? _errorMessage;
        public string? ErrorMessage
        {
            get => _errorMessage;
            set
            {
                if (SetField(ref _errorMessage, value))
                    OnPropertyChanged(nameof(HasError));
            }
        }

        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        private DateTime? _lastUpdated;
        public DateTime? LastUpdated
        {
            get => _lastUpdated;
            set
            {
                if (SetField(ref _lastUpdated, value))
                    OnPropertyChanged(nameof(LastUpdatedDisplay));
            }
        }

        public string LastUpdatedDisplay =>
            LastUpdated.HasValue
                ? $"Обновлено: {LastUpdated.Value:HH:mm:ss}"
                : "Данные ещё не загружены";

        // ============= Коллекции =============

        /// <summary>
        /// Сохранённые города. ObservableCollection — UI сам реагирует
        /// на добавление/удаление (см. Глава 9, раздел 2.5).
        /// </summary>
        public ObservableCollection<City> Cities { get; } = new();

        /// <summary>Прогноз на несколько дней.</summary>
        public ObservableCollection<DailyForecast> Forecast { get; } = new();

        // ============= График LiveCharts2 =============
        // Серия и оси — публичные свойства, к которым привязывается
        // CartesianChart в XAML.

        private ISeries[] _series = Array.Empty<ISeries>();
        public ISeries[] Series
        {
            get => _series;
            set => SetField(ref _series, value);
        }

        public Axis[] XAxes { get; private set; } =
        {
            new Axis
            {
                // DateTimePoint в LiveCharts2 хранит X как DateTime.ToOADate()
                // (число дней от 30.12.1899). Преобразуем обратно через FromOADate.
                Labeler = v =>
                {
                    // Защита от выходящих за границы значений во время первой отрисовки,
                    // когда серия ещё пустая, а оси уже рисуются.
                    try { return DateTime.FromOADate(v).ToString("HH:mm"); }
                    catch { return string.Empty; }
                },
                LabelsPaint = new SolidColorPaint(SKColors.LightGray),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#3A3A52")) { StrokeThickness = 1 },
                // Один час в OADate = 1/24 дня
                UnitWidth = 1.0 / 24.0,
                MinStep   = 3.0 / 24.0
            }
        };

        public Axis[] YAxes { get; private set; } =
        {
            new Axis
            {
                Labeler = v => $"{v:F0}°",
                LabelsPaint = new SolidColorPaint(SKColors.LightGray),
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#3A3A52")) { StrokeThickness = 1 }
            }
        };

        // ============= Команды =============

        public ICommand AddCityCommand   { get; }
        public ICommand RefreshCommand   { get; }
        public ICommand SelectCityCommand { get; }
        public ICommand RemoveCityCommand { get; }

        // ============= Конструктор =============

        public MainViewModel()
        {
            // Команды — см. Глава 9, раздел 4.1
            AddCityCommand    = new RelayCommand(async () => await AddCityAsync(),
                                                 () => !string.IsNullOrWhiteSpace(CityInput) && !IsLoading);
            RefreshCommand    = new RelayCommand(async () => await RefreshAsync(),
                                                 () => SelectedCity != null && !IsLoading);
            SelectCityCommand = new RelayCommand<City>(c =>
                                {
                                    if (c != null) SelectedCity = c;
                                });
            RemoveCityCommand = new RelayCommand<City>(c =>
                                {
                                    if (c == null) return;
                                    Cities.Remove(c);
                                    if (SelectedCity == c)
                                        SelectedCity = Cities.FirstOrDefault();
                                });

            // Города по умолчанию, чтобы сразу было что-то на экране.
            Cities.Add(new City { Name = "Москва",         Country = "Россия",      Latitude = 55.7558, Longitude = 37.6173 });
            Cities.Add(new City { Name = "Санкт-Петербург", Country = "Россия",      Latitude = 59.9343, Longitude = 30.3351 });
            Cities.Add(new City { Name = "Amsterdam",      Country = "Netherlands", Latitude = 52.3676, Longitude = 4.9041  });

            // Таймер автообновления (каждые 10 минут).
            // DispatcherTimer вызывает Tick в UI-потоке, что нам и нужно.
            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(10)
            };
            _refreshTimer.Tick += async (_, _) => await RefreshAsync();
            _refreshTimer.Start();

            // Стартуем с первого города.
            SelectedCity = Cities.First();
        }

        // ============= Логика =============

        /// <summary>
        /// Добавляет новый город по названию из CityInput.
        /// Геокодинг + загрузка погоды происходят асинхронно,
        /// UI при этом не блокируется (см. Главу 6, раздел 3).
        /// </summary>
        private async Task AddCityAsync()
        {
            var name = CityInput.Trim();
            if (string.IsNullOrEmpty(name)) return;

            // Если такой город уже есть — просто переключимся на него.
            var existing = Cities.FirstOrDefault(c =>
                string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                SelectedCity = existing;
                CityInput = string.Empty;
                return;
            }

            IsLoading = true;
            ErrorMessage = null;
            try
            {
                var city = await _weather.GeocodeAsync(name);
                if (city == null)
                {
                    ErrorMessage = $"Город \"{name}\" не найден";
                    return;
                }

                Cities.Add(city);
                CityInput = string.Empty;
                SelectedCity = city; // тут же запустится загрузка погоды
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>Ручное обновление погоды для текущего города.</summary>
        private async Task RefreshAsync()
        {
            if (SelectedCity != null)
                await LoadWeatherAsync(SelectedCity);
        }

        /// <summary>
        /// Загружает данные с сервера и обновляет все привязанные коллекции.
        /// </summary>
        private async Task LoadWeatherAsync(City city)
        {
            IsLoading = true;
            ErrorMessage = null;
            try
            {
                var snapshot = await _weather.GetWeatherAsync(city);

                Current = snapshot.Current;

                // Перезаполняем прогноз.
                Forecast.Clear();
                foreach (var day in snapshot.Daily)
                    Forecast.Add(day);

                // Обновляем график.
                UpdateChart(snapshot.Hourly);

                LastUpdated = DateTime.Now;
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }

        /// <summary>
        /// Перестраивает серию LiveCharts на основе почасовых точек.
        /// </summary>
        private void UpdateChart(System.Collections.Generic.List<HourlyPoint> points)
        {
            if (points.Count == 0)
            {
                Series = Array.Empty<ISeries>();
                return;
            }

            // DateTimePoint — встроенный тип LiveCharts2 для пар (время, значение).
            var values = points
                .Select(p => new DateTimePoint(p.Time, p.Temperature))
                .ToArray();

            Series = new ISeries[]
            {
                new LineSeries<DateTimePoint>
                {
                    Name = "Температура",
                    Values = values,
                    Stroke = new SolidColorPaint(SKColor.Parse("#7AA2F7")) { StrokeThickness = 3 },
                    Fill   = new SolidColorPaint(SKColor.Parse("#7AA2F7").WithAlpha(40)),
                    GeometryStroke = new SolidColorPaint(SKColor.Parse("#7AA2F7")) { StrokeThickness = 2 },
                    GeometryFill   = new SolidColorPaint(SKColors.White),
                    GeometrySize   = 6,
                    LineSmoothness = 0.5
                }
            };
        }
    }
}
