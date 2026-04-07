using System.Globalization;

namespace SUPERMARKETS.Maui.Converters
{
    public class SellerLogoConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is int id && id >= 1 && id <= 12)
                return GetSellerIcon(id);
            return "placeholder.png";
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();

        private static readonly Dictionary<int, string> SellerIcons = new()
        {
            {1, "sellerone.svg"},
            {2, "sellertwo.svg"},
            {3, "sellerthree.svg"},
            {4, "sellerfour.svg"},
            {5, "sellerfive.svg"},
            {6, "sellersix.svg"},
            {7, "sellerseven.svg"},
            {8, "sellereight.svg"},
            {9, "sellernine.svg"},
            {10, "sellerten.svg"},
            {11, "sellereleven.svg"},
            {12, "sellertwelve.svg"}
        };

        string GetSellerIcon(int id)
        {
            return SellerIcons.TryGetValue(id, out var icon)
                ? icon
                : "sellerone.svg"; // fallback
        }
    }
}