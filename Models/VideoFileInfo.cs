using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization; // ДОБАВЛЕНО для игнорирования при сохранении в JSON

namespace Mediaplayerr.Models
{
    public class VideoFileInfo : INotifyPropertyChanged
    {
        private string _fileName;
        private string _filePath;
        private string _fileSize;
        private long _fileSizeBytes;
        private TimeSpan _duration;
        private DateTime _dateAdded;
        private string _thumbnailPath;
        private ImageSource _thumbnailSource;


        public string FileName
        {
            get => _fileName;
            set
            {
                if (_fileName != value)
                {
                    _fileName = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Title));
                }
            }
        }

        public string Title => FileName;

        public string FilePath
        {
            get => _filePath;
            set
            {
                if (_filePath != value)
                {
                    _filePath = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Path));
                }
            }
        }

        public string Path => FilePath;

        public string FileSize
        {
            get => _fileSize;
            set
            {
                if (_fileSize != value)
                {
                    _fileSize = value;
                    OnPropertyChanged();
                }
            }
        }

        public long FileSizeBytes
        {
            get => _fileSizeBytes;
            set
            {
                if (_fileSizeBytes != value)
                {
                    _fileSizeBytes = value;
                    OnPropertyChanged();
                    FileSize = FormatFileSize();
                }
            }
        }

        public TimeSpan Duration
        {
            get => _duration;
            set
            {
                if (_duration != value)
                {
                    _duration = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DurationFormatted));
                }
            }
        }

        public string DurationFormatted => Duration.TotalHours >= 1
            ? Duration.ToString(@"hh\:mm\:ss")
            : Duration.ToString(@"mm\:ss");

        public DateTime DateAdded
        {
            get => _dateAdded;
            set
            {
                if (_dateAdded != value)
                {
                    _dateAdded = value;
                    OnPropertyChanged();
                }
            }
        }

        // Путь к картинке (текст) сохранять МОЖНО и НУЖНО
        public string ThumbnailPath
        {
            get => _thumbnailPath;
            set
            {
                if (_thumbnailPath != value)
                {
                    _thumbnailPath = value;
                    OnPropertyChanged();
                }
            }
        }

        // ИСПРАВЛЕНО: Платформенный ImageSource нельзя сохранять в JSON!
        [JsonIgnore]
        public ImageSource ThumbnailSource
        {
            get => _thumbnailSource;
            set
            {
                if (_thumbnailSource != value)
                {
                    _thumbnailSource = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IconPath));
                }
            }
        }

        // ИСПРАВЛЕНО: Свойство-ссылку тоже игнорируем при сериализации
        [JsonIgnore]
        public ImageSource IconPath => ThumbnailSource;

        public string FormatFileSize()
        {
            if (FileSizeBytes >= 1_073_741_824)
                return $"{FileSizeBytes / 1_073_741_824.0:F1} ГБ";
            if (FileSizeBytes >= 1_048_576)
                return $"{FileSizeBytes / 1_048_576.0:F1} МБ";
            if (FileSizeBytes >= 1024)
                return $"{FileSizeBytes / 1024.0:F1} КБ";
            return $"{FileSizeBytes} Б";
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                    // Шлем сообщение для VideoPage, чтобы та обновила ViewModel
                    MessagingCenter.Send(this, "UpdateCount");
                }
            }
        }
    }   }