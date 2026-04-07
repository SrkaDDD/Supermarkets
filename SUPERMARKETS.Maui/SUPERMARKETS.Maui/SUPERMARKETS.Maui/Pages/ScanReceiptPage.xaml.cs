using SUPERMARKETS.Maui.Services;
using ZXing.Net.Maui;
using static SUPERMARKETS.Maui.Services.ApiService;

namespace SUPERMARKETS.Maui.Pages
{
    public partial class ScanReceiptPage : ContentPage
    {
        private readonly ApiService _api;
        private bool _isProcessing = false;
        private List<ReceiptItemViewModel> _receiptItems = new();
        private string? _storeName;
        private string? _iic;
        private string? _poslovnaJedinica;
        private string? _datum;

        public ScanReceiptPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Provjeri pending frižider stavke (nakon povratka sa Google logina)
            if (AppState.HasPendingFridge)
            {
                var pending = AppState.LoadPendingFridge();
                if (pending?.Items != null && pending.Items.Any())
                {
                    var token = await SecureStorage.GetAsync("jwt_token");
                    if (!string.IsNullOrEmpty(token))
                        _api.SetToken(token);

                    AppState.ClearPendingFridge();
                    await Navigation.PushAsync(new AddToFridgePage(_api, pending.Items, pending.Iic));
                    return;
                }
            }

            // Resetuj stanje — uvijek počni sa skenerom (korisnik se vratio na tab)
            if (!_isProcessing)
            {
                _isProcessing = false;
                _receiptItems.Clear();
                LoadingView.IsVisible = false;
                ResultView.IsVisible  = false;
                ErrorView.IsVisible   = false;
                ScannerView.IsVisible = true;
            }

            BarcodeReader.Options = new ZXing.Net.Maui.BarcodeReaderOptions
            {
                Formats = ZXing.Net.Maui.BarcodeFormats.TwoDimensional,
                AutoRotate = true,
                Multiple = false
            };
            BarcodeReader.IsDetecting = true;
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            BarcodeReader.IsDetecting = false;
        }

        private async void OnBarcodesDetected(object sender, BarcodeDetectionEventArgs e)
        {
            if (_isProcessing) return;

            var barcode = e.Results.FirstOrDefault();
            if (barcode == null) return;

            var url = barcode.Value;

            if (!url.Contains("mapr.tax.gov.me") && !url.Contains("mapr.gov.me"))
                return; // Tiho ignoriši — ne pokazuj alert za svaki QR

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await ProcessReceiptUrl(url);
            });
        }

        private async void OnManualEntryClicked(object sender, EventArgs e)
        {
            var url = await DisplayPromptAsync(
                "Unesi URL računa",
                "Kopiraj URL sa QR koda računa:",
                placeholder: "https://mapr.tax.gov.me/ic/#/verify?...",
                maxLength: 500);

            if (!string.IsNullOrWhiteSpace(url))
                await ProcessReceiptUrl(url);
        }

        private string? ExtractIic(string url)
        {
            try
            {
                var queryStart = url.IndexOf("?");
                if (queryStart < 0) return null;

                var query = url.Substring(queryStart + 1);
                var parts = query.Split('&');

                foreach (var part in parts)
                {
                    var kv = part.Split('=');
                    if (kv.Length == 2 && kv[0].ToLower() == "iic")
                        return kv[1];
                }
                return null;
            }
            catch { return null; }
        }

        private async Task ProcessReceiptUrl(string url)
        {
            _iic = ExtractIic(url);

            if (_isProcessing) return;
            _isProcessing = true;

            BarcodeReader.IsDetecting = false;
            ScannerView.IsVisible = false;
            ErrorView.IsVisible = false;
            ResultView.IsVisible = false;
            LoadingView.IsVisible = true;

            try
            {
                var html = await GetReceiptHtml(url);

                if (string.IsNullOrWhiteSpace(html))
                {
                    ShowError("Nije moguće učitati stranicu računa.");
                    return;
                }

                LoadingStatusLabel.Text = "Obrađujemo stavke...";
                var result = await _api.ParseReceiptAsync(html);

                if (result == null || result.Stavke == null || !result.Stavke.Any())
                {
                    ShowError("Nisu pronađene stavke na računu.");
                    return;
                }

                ShowResult(result);
            }
            catch (Exception ex)
            {
                ShowError($"Greška: {ex.Message}");
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private async Task<string> GetReceiptHtml(string url)
        {
            LoadingStatusLabel.Text = "Povezivanje sa eFiskalizacijom...";
            ReceiptWebView.Source = new UrlWebViewSource { Url = url };

            var maxWait = 120000;
            var interval = 1000;
            var waited = 0;
            var hasContent = false;

            while (waited < maxWait)
            {
                await Task.Delay(interval);
                waited += interval;

                var check = await ReceiptWebView.EvaluateJavaScriptAsync(
                    "document.querySelectorAll('li.invoice-item').length.toString()");

                check = check?.Trim('"');
                if (int.TryParse(check, out var count) && count > 0)
                {
                    hasContent = true;
                    LoadingStatusLabel.Text = $"Pronađeno {count} stavki...";

                    // Klikni dugme za "prikaži sve" i čekaj
                    await ReceiptWebView.EvaluateJavaScriptAsync(@"
                        (function() {
                            var btns = document.querySelectorAll('button');
                            btns.forEach(function(btn) {
                                if (btn.innerText.includes('Prikaži') || 
                                    btn.classList.contains('btn-info')) {
                                    btn.click();
                                }
                            });
                        })()
                    ");
                    await Task.Delay(2000);
                    break;
                }

                var seconds = waited / 1000;
                LoadingStatusLabel.Text = seconds < 10
                    ? "Učitavanje računa..."
                    : seconds < 30
                        ? "Server se malo zakrčio, čekamo..."
                        : seconds < 60
                            ? "Strpite se još malo..."
                            : "Skoro gotovo...";
            }

            if (!hasContent)
                return "";

            var base64Html = await ReceiptWebView.EvaluateJavaScriptAsync(@"
                (function() {
                    try {
                        return btoa(unescape(encodeURIComponent(document.documentElement.outerHTML)));
                    } catch(e) { return ''; }
                })()
            ");

            base64Html = base64Html?.Trim('"');
            if (string.IsNullOrWhiteSpace(base64Html)) return "";

            var bytes = Convert.FromBase64String(base64Html);
            return System.Text.Encoding.UTF8.GetString(bytes);
        }

        private void ShowResult(ReceiptResult result)
        {
            _storeName = result.NazivProdavnice;
            _poslovnaJedinica = result.PoslovnaJedinica;
            _datum = result.Datum;
            _receiptItems = result.Stavke.Select(s => new ReceiptItemViewModel(s)).ToList();

            StoreNameLabel.Text = result.NazivProdavnice ?? "Nepoznata prodavnica";
            DateLabel.Text = result.Datum ?? "";

            var total = _receiptItems.Sum(i => i.CijenaUkupno);
            TotalLabel.Text = $"{total:F2} €";

            ItemsCollection.ItemsSource = _receiptItems;

            LoadingView.IsVisible = false;
            ResultView.IsVisible = true;
        }

        private void ShowError(string message)
        {
            LoadingView.IsVisible = false;
            ErrorLabel.Text = message;
            ErrorView.IsVisible = true;
        }

        private void OnScanNewClicked(object sender, EventArgs e)
        {
            _isProcessing = false;
            _receiptItems.Clear();

            ErrorView.IsVisible = false;
            ResultView.IsVisible = false;
            LoadingView.IsVisible = false;

            ScannerView.IsVisible = true;
            BarcodeReader.IsDetecting = true;
        }

        private async void OnConfirmClicked(object sender, EventArgs e)
        {
            if (!_receiptItems.Any()) return;

            try
            {
                LoadingView.IsVisible = true;
                ResultView.IsVisible = false;
                LoadingStatusLabel.Text = "Osvježavamo cijene u bazi...";

                // 1. Slanje na API za osvježavanje cijena
                var pointsEarned = await _api.ConfirmReceiptAsync(new ConfirmReceiptRequest
                {
                    NazivProdavnice = _storeName,
                    Iic = _iic,
                    PoslovnaJedinica = _poslovnaJedinica,
                    Datum = _datum,
                    Stavke = _receiptItems.Select(i => new ReceiptItemDto
                    {
                        Naziv = i.Naziv,
                        CijenaPoKomadu = i.CijenaPoKomadu,
                        CijenaUkupno = i.CijenaUkupno,
                        Kolicina = i.Kolicina,
                        RegularnaCijena = i.RegularnaCijena
                    }).ToList()
                });

                LoadingView.IsVisible = false;

                var pointsMsg = pointsEarned > 0
                    ? $"\n\n⭐ Čestitamo! Osvojio/la si {pointsEarned} poena!"
                    : "";

                bool addToFridge = await DisplayAlert(
                    "Hvala! 🎉",
                    $"Cijene su uspješno osvježene!{pointsMsg}\n\nŽeliš li dodati kupljene proizvode u svoj frižider?",
                    "Da, dodaj 🧊",
                    "Ne, hvala");

                BarcodeReader.IsDetecting = false;
                ScannerView.IsVisible = false;

                if (addToFridge)
                {
                    var token = await SecureStorage.GetAsync("jwt_token");
                    if (string.IsNullOrEmpty(token))
                    {
                        // 2. Čuvanje pending stavki — sa RegularnaCijena
                        var itemsToSave = _receiptItems.Select(i => new ReceiptItemDto
                        {
                            Naziv = i.Naziv,
                            CijenaPoKomadu = i.CijenaPoKomadu,
                            CijenaUkupno = i.CijenaUkupno,
                            Kolicina = i.Kolicina,
                            RegularnaCijena = i.RegularnaCijena   // ← DODATO
                        }).ToList();

                        await AppState.SavePendingFridge(itemsToSave, _iic ?? "");

                        await DisplayAlert("Potreban nalog",
                            "Za dodavanje u frižider potrebno je da se prijaviš.",
                            "Prijavi se");

                        await Shell.Current.GoToAsync("//login");
                        return;
                    }

                    _api.SetToken(token);

                    // 3. Otvaranje AddToFridgePage — sa RegularnaCijena
                    await Navigation.PushAsync(new AddToFridgePage(
                        _api,
                        _receiptItems.Select(i => new ReceiptItemDto
                        {
                            Naziv = i.Naziv,
                            CijenaPoKomadu = i.CijenaPoKomadu,
                            CijenaUkupno = i.CijenaUkupno,
                            Kolicina = i.Kolicina,
                            RegularnaCijena = i.RegularnaCijena   // ← DODATO
                        }).ToList(),
                        _iic
                    ));
                }
                else
                {
                    OnScanNewClicked(sender, e);
                }
            }
            catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                LoadingView.IsVisible = false;
                await DisplayAlert("Već skenirano ℹ️",
                    "Ovaj račun je već neko skenirao. Hvala na trudu! 🙏",
                    "OK");
                OnScanNewClicked(sender, e);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Greška", ex.Message, "OK");
                ResultView.IsVisible = true;
                LoadingView.IsVisible = false;
            }
        }
    }
}

public class ReceiptItemViewModel
{
    public string? Naziv { get; set; }
    public decimal CijenaPoKomadu { get; set; }
    public decimal CijenaUkupno { get; set; }
    public decimal Kolicina { get; set; }
    public decimal? RegularnaCijena { get; set; }  // Popust uklonjen
    public bool IsMatched { get; set; }
    public string MatchIcon => IsMatched ? "✅" : "🔍";

    public ReceiptItemViewModel(ReceiptItemDto dto)
    {
        Naziv = dto.Naziv;
        CijenaPoKomadu = dto.CijenaPoKomadu;
        CijenaUkupno = dto.CijenaUkupno;
        Kolicina = dto.Kolicina;
        RegularnaCijena = dto.RegularnaCijena;
    }
}

