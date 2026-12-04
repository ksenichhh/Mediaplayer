using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;

namespace Mediaplayerr.ViewModels;

public interface ISelectablePageViewModel : INotifyPropertyChanged
{
    bool IsSelectionMode { get; set; }
    int SelectedCount { get; }
    string SelectionHeaderText { get; }

    ICommand CancelSelectionCommand { get; }
    ICommand ShareCommand { get; }
    ICommand DeleteCommand { get; }

    // null для PlaylistPage (там кнопки "Добавить в" не будет)
    ICommand AddToPlaylistCommand { get; }

    // возвращает пути файлов (или Uri) для Share
    IEnumerable<string> GetSelectedFilePaths();

    // удаление выбранных элементов (и обновление коллекции)
    Task DeleteSelectedAsync();
}