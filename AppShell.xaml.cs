using Mediaplayerr.Services;
using Mediaplayerr.Views;

namespace Mediaplayerr
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Регистрация маршрутов для навигации
            Routing.RegisterRoute("videoplayer", typeof(VideoPlayerPage));
            Routing.RegisterRoute("PlaylistDetail", typeof(PlaylistDetailPage));
            Routing.RegisterRoute("AddMedia", typeof(AddMediaPage));
           
        }
    }
}