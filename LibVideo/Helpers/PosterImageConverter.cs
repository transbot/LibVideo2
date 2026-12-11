using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace LibVideo.Helpers
{
    public class PosterImageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string path = value as string;
            if (string.IsNullOrWhiteSpace(path))
                return null;

            int decodeWidth = 0;
            if (parameter != null)
            {
                int.TryParse(parameter.ToString(), out decodeWidth);
            }

            try
            {
                if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(path, UriKind.Absolute);
                    if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
                    bmp.EndInit();
                    return bmp;
                }

                if (File.Exists(path))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    bmp.UriSource = new Uri(path, UriKind.Absolute);
                    if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
                    bmp.EndInit();
                    if (bmp.CanFreeze) bmp.Freeze();
                    return bmp;
                }
            }
            catch
            {
            }

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
