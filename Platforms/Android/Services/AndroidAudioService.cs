using Android.App;
using Android.Content;
using Android.Database;
using Android.Provider;
using Mediaplayerr.Models;
using Mediaplayerr.Services;

namespace Mediaplayerr.Platforms.Android.Services
{
    public class AndroidAudioService : IAudioService
    {
        public async Task<IList<AudioFile>> GetAllAudiosAsync()
        {
            var audios = new List<AudioFile>();
            await Task.Run(() =>
            {
                var context = global::Android.App.Application.Context;
                var resolver = context.ContentResolver;
                var uri = MediaStore.Audio.Media.ExternalContentUri;

                string[] projection =
                {
                    MediaStore.Audio.Media.InterfaceConsts.Id,
                    MediaStore.Audio.Media.InterfaceConsts.Title,
                    MediaStore.Audio.Media.InterfaceConsts.Artist,
                    MediaStore.Audio.Media.InterfaceConsts.Album,
                    MediaStore.Audio.Media.InterfaceConsts.AlbumId,
                    MediaStore.Audio.Media.InterfaceConsts.Data,
                    MediaStore.Audio.Media.InterfaceConsts.Duration,
                    MediaStore.Audio.Media.InterfaceConsts.Size
                };

                using var cursor = resolver?.Query(uri, projection, null, null, null);
                if (cursor == null) return;

                int idIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Id);
                int titleIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Title);
                int artistIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Artist);
                int albumIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Album);
                int albumIdIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.AlbumId);
                int dataIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Data);
                int durationIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Duration);
                int sizeIdx = cursor.GetColumnIndexOrThrow(MediaStore.Audio.Media.InterfaceConsts.Size);

                while (cursor.MoveToNext())
                {
                    var id = cursor.GetLong(idIdx);
                    var title = cursor.GetString(titleIdx);
                    var artist = cursor.GetString(artistIdx);
                    var album = cursor.GetString(albumIdx);
                    var albumId = cursor.GetLong(albumIdIdx);
                    var path = cursor.GetString(dataIdx);
                    var duration = cursor.GetLong(durationIdx);
                    var size = cursor.GetLong(sizeIdx);

                    if (string.IsNullOrWhiteSpace(title) || duration < 1000) continue;

                    // URI обложки альбома
                    var coverUri = $"content://media/external/audio/albumart/{albumId}";

                    audios.Add(new AudioFile
                    {
                        Id = id.ToString(),
                        Title = title,
                        Artist = artist ?? "Неизвестный исполнитель",
                        Album = album ?? "Неизвестный альбом",
                        FilePath = path,
                        CoverUri = coverUri,
                        Duration = duration,
                        Size = size
                    });
                }
            });
            return audios;
        }
    }
}