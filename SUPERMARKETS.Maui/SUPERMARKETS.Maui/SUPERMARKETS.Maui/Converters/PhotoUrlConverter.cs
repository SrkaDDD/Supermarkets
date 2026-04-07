using System.Globalization;

namespace SUPERMARKETS.Maui.Converters
{
    public class PhotoUrlConverter : IValueConverter
    {
        private const string BaseUrl = "https://api.napopustu.me/api/product/";

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int id && id > 0)
                return BaseUrl + id + "/photo";
            return "placeholder.png";
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}