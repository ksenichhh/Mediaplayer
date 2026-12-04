using Android.Content;
using Android.Provider;
using Android.App;
using Mediaplayerr.Services;
using Android.OS;
using Android.Database;
using AndroidX.Activity.Result;

namespace Mediaplayerr.Platforms.Android
{
    public class FileDeleteService : IFileDeleteService
    {
        public async Task<bool> DeleteVideoAsync(string filePath)
        {
            var result = await DeleteVideosAsync(new[] { filePath });
            return result > 0;
        }
        public async Task<int> DeleteAudiosAsync(IEnumerable<string> filePaths)
        {
            return await DeleteMediaAsync(
                filePaths,
                MediaStore.Audio.Media.ExternalContentUri);
        }

        public async Task<int> DeleteVideosAsync(IEnumerable<string> filePaths)
        {
            return await DeleteMediaAsync(
                filePaths,
                MediaStore.Video.Media.ExternalContentUri);
        }



        private global::Android.Net.Uri? GetMediaUriFromPath(
    ContentResolver resolver,
    string filePath,
    global::Android.Net.Uri contentUri)
        {
            try
            {
                string[] projection = new string[] { "_id" };
                string selection = "_data=?";
                string[] selectionArgs = new string[] { filePath };

                using var cursor =
                    resolver.Query(contentUri, projection, selection, selectionArgs, null);

                if (cursor != null && cursor.MoveToFirst())
                {
                    int idColumn = cursor.GetColumnIndex("_id");
                    if (idColumn >= 0)
                    {
                        long id = cursor.GetLong(idColumn);
                        return global::Android.Net.Uri
                            .WithAppendedPath(contentUri, id.ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                
            }

            return null;
        }

        private async Task<int> DeleteMediaAsync(
    IEnumerable<string> filePaths,
    global::Android.Net.Uri contentUri)
        {
            int deletedCount = 0;
            var context = global::Android.App.Application.Context;
            var resolver = context.ContentResolver;

            try
            {
                var uris = new List<global::Android.Net.Uri>();

                foreach (var path in filePaths)
                {
                    var uri = GetMediaUriFromPath(resolver, path, contentUri);
                    if (uri != null)
                        uris.Add(uri);
                }

                if (uris.Count == 0)
                    return 0;

                if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
                {
                    var pendingIntent = MediaStore.CreateDeleteRequest(resolver, uris);
                    var activity = Platform.CurrentActivity;

                    if (activity == null)
                        return 0;

                    var tcs = new TaskCompletionSource<bool>();
                    var senderRequest =
                        new IntentSenderRequest.Builder(pendingIntent.IntentSender).Build();

                    if (activity is MainActivity mainActivity)
                    {
                        mainActivity.LaunchDeleteRequest(senderRequest, granted =>
                        {
                            tcs.TrySetResult(granted);
                        });

                        bool granted = await tcs.Task;
                        if (granted)
                            deletedCount = uris.Count;
                    }
                }
                else
                {
                    foreach (var uri in uris)
                    {
                        int rows = resolver.Delete(uri, null, null);
                        if (rows > 0) deletedCount++;
                    }
                }
            }
            catch (Exception ex)
            {
                
            }

            return deletedCount;
        }
    }
}