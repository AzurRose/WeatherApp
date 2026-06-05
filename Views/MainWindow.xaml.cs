using System.Windows;

namespace WeatherApp.Views
{
    /// <summary>
    /// Code-behind главного окна. По канонам MVVM (см. Главу 9 методички)
    /// здесь не должно быть никакой бизнес-логики — она вся находится в
    /// MainViewModel. Этот класс нужен только для генерации XAML-разметки.
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
    }
}
