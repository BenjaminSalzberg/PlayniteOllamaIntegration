using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace OllamaIntegration
{
    /// <summary>Returns true when the value is non-null; used to enable/disable buttons.</summary>
    public class NullToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type t, object p, CultureInfo c)
        {
            return value != null;
        }

        public object ConvertBack(object value, Type t, object p, CultureInfo c)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>Maps a chat bubble role to a background brush.</summary>
    public class RoleToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type t, object p, CultureInfo c)
        {
            return value?.ToString() == "User"
                ? new SolidColorBrush(Color.FromRgb(0x1a, 0x73, 0xe8))
                : new SolidColorBrush(Color.FromRgb(0x3a, 0x3a, 0x3a));
        }

        public object ConvertBack(object value, Type t, object p, CultureInfo c)
        {
            throw new NotImplementedException();
        }
    }
}