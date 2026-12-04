using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Mediaplayerr.Models
{
    public class AudioFile : INotifyPropertyChanged
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Album { get; set; }
        public string FilePath { get; set; }

        private string _coverUri;
        public string CoverUri
        {
            get => _coverUri;
            set
            {
                if (_coverUri == value) return;
                _coverUri = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CoverSource));
            }
        }

        public long Duration { get; set; }
        public long Size { get; set; }

        public string FormattedDuration =>
            TimeSpan.FromMilliseconds(Duration).ToString(@"mm\:ss");

        public string FormattedSize => FormatSize(Size);

        public string FileName
        {
            get
            {
                if (!string.IsNullOrEmpty(FilePath))
                    return System.IO.Path.GetFileName(FilePath);
                return Title ?? "Неизвестный файл";
            }
        }

        /// "Исполнитель — Альбом"
        public string ArtistAlbum
        {
            get
            {
                var artist = Artist;
                if (artist == "<unknown>") artist = null;

                if (!string.IsNullOrEmpty(artist) && !string.IsNullOrEmpty(Album))
                    return $"{artist} — {Album}";
                if (!string.IsNullOrEmpty(artist))
                    return artist;
                if (!string.IsNullOrEmpty(Album))
                    return Album;
                return "Неизвестный исполнитель";
            }
        }

        [JsonIgnore]
        public Microsoft.Maui.Controls.ImageSource CoverSource => BuildCoverSource();

        private ImageSource BuildCoverSource()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(CoverUri))
                    return ImageSource.FromFile("default_cover.png");

                string uri = CoverUri.Trim();

                if (uri.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    return ImageSource.FromUri(new Uri(uri));

                if (uri.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
                {
#if ANDROID
                    // ✅ Проверяем, можно ли вообще открыть этот content://
                    try
                    {
                        var resolver = global::Android.App.Application.Context.ContentResolver;
                        using (var testStream = resolver.OpenInputStream(global::Android.Net.Uri.Parse(uri)))
                        {
                            if (testStream == null)
                                return ImageSource.FromFile("default_cover.png");
                        }
                    }
                    catch
                    {
                        return ImageSource.FromFile("default_cover.png");
                    }

                    // Если открывается — возвращаем поток для отображения
                    string capturedUri = uri;
                    return ImageSource.FromStream(() =>
                    {
                        try
                        {
                            var resolver = global::Android.App.Application.Context.ContentResolver;
                            return resolver.OpenInputStream(global::Android.Net.Uri.Parse(capturedUri));
                        }
                        catch
                        {
                            return null;
                        }
                    });
#else
            return ImageSource.FromFile("default_cover.png");
#endif
                }

                string path = uri.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
                    ? new Uri(uri).LocalPath
                    : uri;

                if (System.IO.File.Exists(path))
                    return ImageSource.FromFile(path);

                return ImageSource.FromFile("default_cover.png");
            }
            catch
            {
                return ImageSource.FromFile("default_cover.png");
            }
        }

        /// <summary>"03:45" формат</summary>
        public string DurationFormatted
        {
            get
            {
                try
                {
                    var ts = TimeSpan.FromMilliseconds(Duration);
                    if (ts.TotalHours >= 1)
                        return $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
                    return $"{ts.Minutes:D2}:{ts.Seconds:D2}";
                }
                catch
                {
                    return "00:00";
                }
            }
        }

        /// <summary>"5.3 МБ" формат</summary>
        public string FileSizeFormatted
        {
            get
            {
                try
                {
                    return FormatSize(Size);
                }
                catch
                {
                    return "0 Б";
                }
            }
        }

        private static string FormatSize(long bytes)
        {
            string[] sizes = { "Б", "КБ", "МБ", "ГБ" };
            double len = bytes;
            int order = 0;

            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }

            return $"{len:0.#} {sizes[order]}";
        }

        private bool _isSelected;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                OnPropertyChanged();
                MessagingCenter.Send(this, "UpdateCount");
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(
            [CallerMemberName] string name = "")
        {
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(name));
        }
    }
}