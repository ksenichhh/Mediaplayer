using Android.Content;
using Android.Database;
using Android.Graphics;
using Android.Provider;
using Mediaplayerr.Models;
using Mediaplayerr.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mediaplayerr.Platforms.Android.Services
{
    public class VideoScannerService : IVideoScannerService
    {
        public async Task<List<VideoFileInfo>> GetAllVideosAsync()
        {
            return await Task.Run(() =>
            {
                var videos = new List<VideoFileInfo>();

                var context = Platform.CurrentActivity ?? Platform.AppContext;

                // URI для запроса видеофайлов из MediaStore
                var uri = MediaStore.Video.Media.ExternalContentUri;

                // Столбцы которые хотим получить
                string[] projection = new string[]
                {
                    MediaStore.Video.Media.InterfaceConsts.Id,
                    MediaStore.Video.Media.InterfaceConsts.DisplayName,
                    MediaStore.Video.Media.InterfaceConsts.Data,      // полный путь
                    MediaStore.Video.Media.InterfaceConsts.Size,
                    MediaStore.Video.Media.InterfaceConsts.Duration,
                    MediaStore.Video.Media.InterfaceConsts.DateAdded
                };

                // Сортировка по дате добавления (новые сверху)
                string sortOrder = $"{MediaStore.Video.Media.InterfaceConsts.DateAdded} DESC";

                ICursor cursor = null;

                try
                {
                    cursor = context.ContentResolver.Query(
                        uri,
                        projection,
                        null,  // selection
                        null,  // selectionArgs
                        sortOrder
                    );

                    if (cursor != null && cursor.MoveToFirst())
                    {
                        int idColumn = cursor.GetColumnIndexOrThrow(
                            MediaStore.Video.Media.InterfaceConsts.Id);
                        int nameColumn = cursor.GetColumnIndexOrThrow(
                            MediaStore.Video.Media.InterfaceConsts.DisplayName);
                        int pathColumn = cursor.GetColumnIndexOrThrow(
                            MediaStore.Video.Media.InterfaceConsts.Data);
                        int sizeColumn = cursor.GetColumnIndexOrThrow(
                            MediaStore.Video.Media.InterfaceConsts.Size);
                        int durationColumn = cursor.GetColumnIndexOrThrow(
                            MediaStore.Video.Media.InterfaceConsts.Duration);
                        int dateColumn = cursor.GetColumnIndexOrThrow(
                            MediaStore.Video.Media.InterfaceConsts.DateAdded);

                        do
                        {
                            try
                            {
                                long id = cursor.GetLong(idColumn);
                                string name = cursor.GetString(nameColumn) ?? "Неизвестно";
                                string path = cursor.GetString(pathColumn) ?? "";
                                long size = cursor.GetLong(sizeColumn);
                                long durationMs = cursor.GetLong(durationColumn);
                                long dateAddedSeconds = cursor.GetLong(dateColumn);

                                // Пропускаем файлы с нулевым размером
                                if (size == 0 || string.IsNullOrEmpty(path))
                                    continue;

                                // Проверяем существование файла
                                if (!File.Exists(path))
                                    continue;

                                var videoInfo = new VideoFileInfo
                                {
                                    FileName = name,
                                    FilePath = path,
                                    FileSizeBytes = size,
                                    Duration = TimeSpan.FromMilliseconds(durationMs),
                                    DateAdded = DateTimeOffset
                                        .FromUnixTimeSeconds(dateAddedSeconds)
                                        .LocalDateTime
                                };
                                videoInfo.FileSize = videoInfo.FormatFileSize();

                                // Генерация миниатюры
                                videoInfo.ThumbnailSource = LoadThumbnail(id, context);

                                videos.Add(videoInfo);
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine(
                                    $"Ошибка чтения видео: {ex.Message}");
                            }

                        } while (cursor.MoveToNext());
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Ошибка сканирования видео: {ex.Message}");
                }
                finally
                {
                    cursor?.Close();
                }

                return videos;
            });
        }

        /// <summary>
        /// Загрузка миниатюры видео через MediaStore
        /// </summary>
        private ImageSource LoadThumbnail(long videoId, global::Android.Content.Context context)
        {
            try
            {
                var contentUri = ContentUris.WithAppendedId(
                    MediaStore.Video.Media.ExternalContentUri, videoId);

                Bitmap bitmap = null;

                if (OperatingSystem.IsAndroidVersionAtLeast(29))
                {
                    var size = new global::Android.Util.Size(256, 256);
                    bitmap = context.ContentResolver.LoadThumbnail(contentUri, size, null);
                }
                else
                {
#pragma warning disable CA1422
                    bitmap = MediaStore.Video.Thumbnails.GetThumbnail(
                        context.ContentResolver,
                        videoId,
                        VideoThumbnailKind.MiniKind,
                        null
                    );
#pragma warning restore CA1422
                }

                if (bitmap != null)
                {
                    // Конвертируем в массив байтов вместо Stream
                    byte[] imageBytes;
                    using (var stream = new MemoryStream())
                    {
                        bitmap.Compress(Bitmap.CompressFormat.Jpeg, 75, stream);
                        imageBytes = stream.ToArray();
                    }
                    bitmap.Recycle();

                    // Создаём ImageSource из нового потока каждый раз
                    return ImageSource.FromStream(() => new MemoryStream(imageBytes));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Ошибка загрузки миниатюры: {ex.Message}");
            }

            return null;
        }
    }
}
