using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WeatherApp.ViewModels
{
    /// <summary>
    /// Базовый класс для всех ViewModel'ей. Реализует INotifyPropertyChanged
    /// согласно паттерну из методички (Глава 9, раздел 2.4).
    ///
    /// Чтобы UI автоматически обновлялся при изменении свойств, ViewModel
    /// должна сообщать об этом через событие PropertyChanged. Метод
    /// SetField() инкапсулирует стандартный шаблон "проверить-изменить-уведомить".
    /// </summary>
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// Вызывает событие PropertyChanged для указанного свойства.
        /// [CallerMemberName] подставляет имя свойства автоматически,
        /// если параметр не передан.
        /// </summary>
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Удобный хелпер: устанавливает поле, если значение изменилось,
        /// и автоматически вызывает OnPropertyChanged.
        /// Возвращает true, если значение действительно поменялось.
        /// </summary>
        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
