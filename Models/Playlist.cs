using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Linq; // Добавить этот using

namespace Mediaplayerr.Models
{
    public class Playlist : INotifyPropertyChanged
    {
        private string _name;
        private string _imagePath;
        private DateTime _creationDate;
        // Keep AudioFiles and VideoFiles for type-specific access if needed (e.g., filtering),
        // but MixedFiles will be the primary source for order and total counts.
        private ObservableCollection<AudioFile> _audioFiles;
        private ObservableCollection<VideoFileInfo> _videoFiles;
        private ObservableCollection<object> _mixedFiles; // Эта коллекция будет хранить элементы в порядке добавления

        public string Id { get; set; }

        private bool _isSelected;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Description { get; set; }

        public string ImagePath
        {
            get => _imagePath;
            set
            {
                if (_imagePath != value)
                {
                    _imagePath = value;
                    OnPropertyChanged();
                }
            }
        }

        public DateTime CreationDate
        {
            get => _creationDate;
            set
            {
                if (_creationDate != value)
                {
                    _creationDate = value;
                    OnPropertyChanged();
                }
            }
        }

        // Эти коллекции будут использоваться для удобства (например, при добавлении),
        // но MixedFiles определяет порядок.
        public ObservableCollection<AudioFile> AudioFiles
        {
            get => _audioFiles ??= new ObservableCollection<AudioFile>();
            set
            {
                if (_audioFiles != value)
                {
                    _audioFiles = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<VideoFileInfo> VideoFiles
        {
            get => _videoFiles ??= new ObservableCollection<VideoFileInfo>();
            set
            {
                if (_videoFiles != value)
                {
                    _videoFiles = value;
                    OnPropertyChanged();
                }
            }
        }

        // Эта коллекция должна содержать все элементы в порядке добавления
        public ObservableCollection<object> MixedFiles
        {
            get => _mixedFiles ??= new ObservableCollection<object>();
            set
            {
                if (_mixedFiles != value)
                {
                    _mixedFiles = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(TotalItems)); // Обновляем зависимые свойства
                    OnPropertyChanged(nameof(TotalDurationFormatted)); // Обновляем зависимые свойства
                }
            }
        }

        public int TotalItems
        {
            get => MixedFiles.Count; // Теперь общее количество - это просто количество в MixedFiles
        }

        public string TotalDurationFormatted => GetTotalDurationFormatted();

        public PlaylistType Type { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private string GetTotalDurationFormatted()
        {
            var totalMilliseconds = CalculateTotalMilliseconds();

            if (totalMilliseconds <= 0)
                return "00:00";

            var timeSpan = TimeSpan.FromMilliseconds(totalMilliseconds);

            return timeSpan.TotalHours >= 1
                ? timeSpan.ToString(@"hh\:mm\:ss")
                : timeSpan.ToString(@"mm\:ss");
        }

        private long CalculateTotalMilliseconds()
        {
            long total = 0;
            foreach (var item in MixedFiles) // Итерируем MixedFiles для расчета общей длительности
            {
                if (item is AudioFile audio)
                {
                    total += audio.Duration;
                }
                else if (item is VideoFileInfo video)
                {
                    total += (long)video.Duration.TotalMilliseconds;
                }
            }
            return total;
        }

        // Метод для добавления AudioFile в плейлист
        public void AddAudioFile(AudioFile audioFile)
        {
            if (audioFile == null)
                return;

            // Проверяем на дубликаты в MixedFiles (по FilePath)
            if (MixedFiles.Any(x => (x is AudioFile a && a.FilePath == audioFile.FilePath)))
            {
                return; // Элемент уже существует
            }

            AudioFiles.Add(audioFile); // Добавляем в коллекцию по типу
            MixedFiles.Add(audioFile); // Добавляем в смешанную коллекцию для сохранения порядка

            OnPropertyChanged(nameof(TotalItems));
            OnPropertyChanged(nameof(TotalDurationFormatted));
        }

        public void AddVideoFile(VideoFileInfo videoFile)
        {
            if (videoFile == null) return;

            // Проверяем на дубликаты в MixedFiles (по FilePath)
            if (MixedFiles.Any(x => (x is VideoFileInfo v && v.FilePath == videoFile.FilePath)))
            {
                return; // Элемент уже существует
            }

            VideoFiles.Add(videoFile); // Добавляем в коллекцию по типу
            MixedFiles.Add(videoFile); // Добавляем в смешанную коллекцию для сохранения порядка

            OnPropertyChanged(nameof(TotalItems));
            OnPropertyChanged(nameof(TotalDurationFormatted));
        }

        // Метод для удаления AudioFile из плейлиста
        public bool RemoveAudioFile(string filePath)
        {
            bool removedFromAudio = false;
            var audioFile = AudioFiles.FirstOrDefault(a => a.FilePath == filePath);
            if (audioFile != null)
            {
                removedFromAudio = AudioFiles.Remove(audioFile);
            }

            bool removedFromMixed = false;
            var mixedItem = MixedFiles.FirstOrDefault(m => m is AudioFile a && a.FilePath == filePath);
            if (mixedItem != null)
            {
                removedFromMixed = MixedFiles.Remove(mixedItem);
            }

            if (removedFromAudio || removedFromMixed) // Если хоть откуда-то удалено
            {
                OnPropertyChanged(nameof(TotalItems));
                OnPropertyChanged(nameof(TotalDurationFormatted));
                return true;
            }
            return false;
        }

        public bool RemoveVideoFile(string filePath)
        {
            bool removedFromVideo = false;
            var videoFile = VideoFiles.FirstOrDefault(v => v.FilePath == filePath);
            if (videoFile != null)
            {
                removedFromVideo = VideoFiles.Remove(videoFile);
            }

            bool removedFromMixed = false;
            var mixedItem = MixedFiles.FirstOrDefault(m => m is VideoFileInfo v && v.FilePath == filePath);
            if (mixedItem != null)
            {
                removedFromMixed = MixedFiles.Remove(mixedItem);
            }

            if (removedFromVideo || removedFromMixed) // Если хоть откуда-то удалено
            {
                OnPropertyChanged(nameof(TotalItems));
                OnPropertyChanged(nameof(TotalDurationFormatted));
                return true;
            }
            return false;
        }
    }

    public enum PlaylistType
    {
        Audio,
        Video,
        Mixed
    }
}