using Mediaplayerr.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Mediaplayerr.Converters
{
    public class MediaFileToPathConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is AudioFile audioFile)
            {
                return Tuple.Create("audio", audioFile.FilePath);
            }
            else if (value is VideoFileInfo videoFile)
            {
                return Tuple.Create("video", videoFile.FilePath);
            }

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
