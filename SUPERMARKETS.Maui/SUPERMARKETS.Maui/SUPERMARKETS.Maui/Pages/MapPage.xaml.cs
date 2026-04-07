using SUPERMARKETS.Maui.Services;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class MapPage : ContentPage
    {
        private readonly List<StoreGroup>? _stores;
        private readonly List<SellerLocation>? _sellerLocations;
        private readonly string? _sellerName;
        private readonly double? _userLat;
        private readonly double? _userLon;

        // Konstruktor za optimizaciju (stari)
        public MapPage(List<StoreGroup> stores)
        {
            InitializeComponent();
            _stores = stores;
        }

        // Konstruktor za prikaz lokacija jednog sellera (novi)
        public MapPage(string sellerName, List<SellerLocation> locations, double? userLat = null, double? userLon = null)
        {
            InitializeComponent();
            _sellerName = sellerName;
            _sellerLocations = locations;
            _userLat = userLat;
            _userLon = userLon;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (_sellerLocations != null)
                LoadMapForSeller();
            else
                LoadMap();
        }

        private void LoadMap()
        {
            var validStores = _stores
                .Where(s => s.Latitude.HasValue && s.Longitude.HasValue)
                .ToList();

            if (!validStores.Any())
            {
                MapWebView.IsVisible = false;
                NoLocationLabel.IsVisible = true;
                return;
            }

            var centerLat = validStores.Average(s => s.Latitude!.Value);
            var centerLon = validStores.Average(s => s.Longitude!.Value);
            var inv = System.Globalization.CultureInfo.InvariantCulture;

            // Gradimo markers JSON array
            var markersJson = "[" + string.Join(",", validStores.Select(s =>
            {
                var itemList = string.Join("<br>", s.Items.Take(5)
                    .Select(it => "• " + EscapeJs(it.ProductName) + " — " + it.Price.ToString("F2") + " €"));
                if (s.Items.Count > 5)
                    itemList += "<br><i>+" + (s.Items.Count - 5) + " još...</i>";

                var addressLine = !string.IsNullOrEmpty(s.Address)
                    ? "<br><small>" + EscapeJs(s.Address) + "</small>" : "";

                var popup = "<b>" + EscapeJs(s.SellerName) + "</b>" + addressLine +
                            "<br><b style='color:#E63946'>" + s.Subtotal.ToString("F2") + " €</b>" +
                            "<br><br>" + itemList;

                return "{\"lat\":" + s.Latitude!.Value.ToString("G", inv) +
                       ",\"lon\":" + s.Longitude!.Value.ToString("G", inv) +
                       ",\"popup\":\"" + popup + "\"}";
            })) + "]";

            var centerLatStr = centerLat.ToString("G", inv);
            var centerLonStr = centerLon.ToString("G", inv);

            // Koristimo string concatenation da izbjegnemo probleme sa {} u interpolaciji
            var html = "<!DOCTYPE html><html><head>" +
                "<meta name='viewport' content='width=device-width,initial-scale=1.0'>" +
                "<link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css'/>" +
                "<script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>" +
                "<style>*{margin:0;padding:0;box-sizing:border-box}body{background:#1a1a1a}#map{width:100vw;height:100vh}</style>" +
                "</head><body><div id='map'></div><script>" +

                // Inicijalizacija mape
                "var map=L.map('map').setView([" + centerLatStr + "," + centerLonStr + "],13);" +

                // OpenStreetMap tiles — bez {s} subdomene da izbjegnemo CORS probleme
                "L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png'," +
                "{attribution:'&copy; OpenStreetMap',maxZoom:19}).addTo(map);" +

                // Custom ikona
                "var icon=L.divIcon({" +
                "html:'<div style=\"background:#E63946;color:white;border-radius:50%;" +
                "width:40px;height:40px;display:flex;align-items:center;justify-content:center;" +
                "font-size:20px;box-shadow:0 2px 8px rgba(0,0,0,0.5)\">🏪</div>'," +
                "iconSize:[40,40],iconAnchor:[20,20],popupAnchor:[0,-20],className:''});" +

                // Markeri
                "var markers=" + markersJson + ";" +
                "markers.forEach(function(m){" +
                "L.marker([m.lat,m.lon],{icon:icon})" +
                ".addTo(map)" +
                ".bindPopup(m.popup,{maxWidth:260});" +
                "});" +

                "</script></body></html>";

            MapWebView.Source = new HtmlWebViewSource { Html = html };

            //MapWebView.Navigated += async (s, e) =>
            //{
            //    var result = await MapWebView.EvaluateJavaScriptAsync(
            //        "JSON.stringify(markers)");
            //    await DisplayAlert("Markers JS", result ?? "null", "OK");
            //};
        }

        private string EscapeJs(string? s) =>
    (s ?? "")
        .Replace("\\", "\\\\")
        .Replace("\"", "\\\"")
        .Replace("'", "&#39;")
        .Replace("\n", " ")
        .Replace("\r", "");

        private void LoadMapForSeller()
        {
            MapTitle.Text = $"📍 {_sellerName}";

            var validLocs = _sellerLocations!
                .Where(l => l.Latitude.HasValue && l.Longitude.HasValue)
                .ToList();

            if (!validLocs.Any())
            {
                MapWebView.IsVisible = false;
                NoLocationLabel.IsVisible = true;
                return;
            }

            var inv = System.Globalization.CultureInfo.InvariantCulture;

            // Ako imamo GPS, centriraj na korisnika
            var centerLat = _userLat ?? validLocs.Average(l => l.Latitude!.Value);
            var centerLon = _userLon ?? validLocs.Average(l => l.Longitude!.Value);

            var markersJson = "[" + string.Join(",", validLocs.Select(l =>
            {
                var address = !string.IsNullOrEmpty(l.Address) ? EscapeJs(l.Address) : "";
                var city = !string.IsNullOrEmpty(l.City) ? EscapeJs(l.City) : "";
                var popup = "<b>" + EscapeJs(_sellerName) + "</b>" +
                            (address.Length > 0 ? "<br><small>" + address + (city.Length > 0 ? ", " + city : "") + "</small>" : "");

                return "{\"lat\":" + l.Latitude!.Value.ToString("G", inv) +
                       ",\"lon\":" + l.Longitude!.Value.ToString("G", inv) +
                       ",\"popup\":\"" + popup + "\"}";
            })) + "]";

            var zoom = validLocs.Count == 1 ? "15" : "13";
            var centerLatStr = centerLat.ToString("G", inv);
            var centerLonStr = centerLon.ToString("G", inv);

            var html = "<!DOCTYPE html><html><head>" +
                "<meta name='viewport' content='width=device-width,initial-scale=1.0'>" +
                "<link rel='stylesheet' href='https://unpkg.com/leaflet@1.9.4/dist/leaflet.css'/>" +
                "<script src='https://unpkg.com/leaflet@1.9.4/dist/leaflet.js'></script>" +
                "<style>*{margin:0;padding:0;box-sizing:border-box}body{background:#1a1a1a}#map{width:100vw;height:100vh}</style>" +
                "</head><body><div id='map'></div><script>" +
                "var map=L.map('map').setView([" + centerLatStr + "," + centerLonStr + "]," + zoom + ");" +
                "L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png'," +
                "{attribution:'&copy; OpenStreetMap',maxZoom:19}).addTo(map);" +
                "var icon=L.divIcon({" +
                "html:'<div style=\"background:#E63946;color:white;border-radius:50%;" +
                "width:40px;height:40px;display:flex;align-items:center;justify-content:center;" +
                "font-size:20px;box-shadow:0 2px 8px rgba(0,0,0,0.5)\">📍</div>'," +
                "iconSize:[40,40],iconAnchor:[20,20],popupAnchor:[0,-20],className:''});" +
                "var markers=" + markersJson + ";" +
                "markers.forEach(function(m){" +
                "L.marker([m.lat,m.lon],{icon:icon})" +
                ".addTo(map)" +
                ".bindPopup(m.popup,{maxWidth:260});" +
                "});" +

                // Korisnikova lokacija
                (_userLat.HasValue && _userLon.HasValue ?
                "var userIcon=L.divIcon({" +
                "html:'<div style=\"background:#4CAF50;color:white;border-radius:50%;" +
                "width:36px;height:36px;display:flex;align-items:center;justify-content:center;" +
                "font-size:18px;box-shadow:0 2px 8px rgba(0,0,0,0.5);border:3px solid white\">👤</div>'," +
                "iconSize:[36,36],iconAnchor:[18,18],popupAnchor:[0,-18],className:''});" +
                "L.marker([" + _userLat.Value.ToString("G", inv) + "," + _userLon.Value.ToString("G", inv) + "],{icon:userIcon})" +
                ".addTo(map).bindPopup('<b>Vaša lokacija</b>');"
                : "") +

                "</script></body></html>";

            MapWebView.Source = new HtmlWebViewSource { Html = html };
        }

        private async void OnBackClicked(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
}
