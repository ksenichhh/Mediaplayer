using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#if ANDROID
using Android;

namespace Mediaplayerr.Permissions
{
    public class ReadMediaVideoPermission : Microsoft.Maui.ApplicationModel.Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[]
            RequiredPermissions
        {
            get
            {
                var permissions = new List<(string, bool)>();

                if (OperatingSystem.IsAndroidVersionAtLeast(33))
                {
                    permissions.Add(
                        (Manifest.Permission.ReadMediaVideo, true));
                }
                else
                {
                    permissions.Add(
                        (Manifest.Permission.ReadExternalStorage, true));
                }

                return permissions.ToArray();
            }
        }
    }
}
    
#endif