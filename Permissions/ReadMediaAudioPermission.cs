#if ANDROID
using Android;

namespace Mediaplayerr.Permissions
{
    /// <summary>
    /// Разрешение для чтения аудиофайлов на Android 13+
    /// </summary>
    public class ReadMediaAudioPermission :
        Microsoft.Maui.ApplicationModel.Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[]
            RequiredPermissions
        {
            get
            {
                var permissions = new List<(string, bool)>();

                if (OperatingSystem.IsAndroidVersionAtLeast(33))
                {
                    // Android 13+ (API 33): READ_MEDIA_AUDIO
                    permissions.Add(
                        (Manifest.Permission.ReadMediaAudio, true));
                }
                else
                {
                    // Старые версии: READ_EXTERNAL_STORAGE
                    permissions.Add(
                        (Manifest.Permission.ReadExternalStorage, true));
                }

                return permissions.ToArray();
            }
        }
    }
}
#endif