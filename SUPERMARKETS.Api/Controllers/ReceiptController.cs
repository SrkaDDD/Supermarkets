using HtmlAgilityPack;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;
using System.Globalization;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReceiptController : ControllerBase
    {
        private readonly SupermarketsContext _db;
        private readonly ILogger<ReceiptController> _logger;

        public ReceiptController(SupermarketsContext db, ILogger<ReceiptController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // POST api/receipt/parse
        [HttpPost("parse")]
        [AllowAnonymous]
        public IActionResult ParseReceipt([FromBody] ParseReceiptRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Html))
                return BadRequest("HTML je prazan.");

            var doc = new HtmlDocument();
            doc.LoadHtml(request.Html);



            // Izvuci PoslovnaJedinica iz naslova h4
            var invoiceTitle = doc.DocumentNode
                .SelectSingleNode("//h4[contains(@class,'invoice-title')]")
                ?.InnerText?.Trim();

            string? poslovnaJedinica = null;
            if (!string.IsNullOrWhiteSpace(invoiceTitle))
            {
                // Format: "Račun ly497ce930/1012126/2026/vs891hi882"
                var parts = invoiceTitle.Split(' ');
                if (parts.Length >= 2)
                {
                    var codePart = parts[1].Split('/');
                    if (codePart.Length > 0)
                        poslovnaJedinica = codePart[0];
                }
            }


            var storeName = doc.DocumentNode
                .SelectSingleNode("//li[contains(@class,'invoice-basic-info--business-name')]")
                ?.InnerText?.Trim();
            storeName = HtmlEntity.DeEntitize(storeName ?? "");

            var date = doc.DocumentNode
                .SelectSingleNode("//li[contains(@class,'invoice-basic-info--date')]")
                ?.InnerText?.Trim();

            var sections = doc.DocumentNode
                .SelectNodes("//section[contains(@class,'invoice-items')]");

            var mainSection = sections?.FirstOrDefault(s =>
                s.SelectSingleNode(".//ul[contains(@class,'invoice-rate-list')]") == null);

            var items = new List<ReceiptItemDto>();

            if (mainSection != null)
            {
                var invoiceItems = mainSection
                    .SelectNodes(".//li[@class='invoice-item']");

                if (invoiceItems != null)
                {
                    foreach (var item in invoiceItems)
                    {
                        if (item.ParentNode?.Name == "li") continue;

                        var naziv = item
                            .SelectSingleNode(".//*[contains(@class,'invoice-item--title')]")
                            ?.InnerText?.Trim();
                        naziv = HtmlEntity.DeEntitize(naziv ?? "");

                        var cijenaPoKomadu = item
                            .SelectSingleNode(".//*[contains(@class,'invoice-item--unit-price')]")
                            ?.InnerText?.Trim();

                        var cijenaUkupno = item
                            .SelectSingleNode(".//*[contains(@class,'invoice-item--price')]")
                            ?.InnerText?.Trim();

                        var kolicina = item
                            .SelectSingleNode(".//*[contains(@class,'invoice-item--quantity')]")
                            ?.InnerText?.Trim();

                        // lokalna varijabla, ne ide u DTO
                        var popust = item
                            .SelectSingleNode(".//li[contains(@class,'invoice-item--heading')]" +
                                "//*[contains(@class,'invoice-item--discount')]//span")
                            ?.InnerText?.Trim();

                        if (popust != null && !popust.Contains('%'))
                            popust = null;

                        decimal? regularnaCijena = null;
                        if (!string.IsNullOrWhiteSpace(popust))
                        {
                            var popustStr = popust.Replace("%", "").Replace(",", ".").Trim();
                            if (decimal.TryParse(popustStr, NumberStyles.Any,
                                CultureInfo.InvariantCulture, out var pct)
                                && pct > 0 && pct < 100)
                            {
                                regularnaCijena = Math.Round(
                                    ParseCijena(cijenaPoKomadu) / (1 - pct / 100), 2);
                            }
                        }

                        // Ako nema popusta, regularna = trenutna cijena
                        regularnaCijena = regularnaCijena ?? ParseCijena(cijenaPoKomadu);

                        if (!string.IsNullOrEmpty(naziv))
                        {
                            items.Add(new ReceiptItemDto
                            {
                                Naziv = naziv,
                                CijenaPoKomadu = ParseCijena(cijenaPoKomadu),
                                CijenaUkupno = ParseCijena(cijenaUkupno),
                                Kolicina = ParseKolicina(kolicina),
                                JedinicaMjere = ExtractJedinica(kolicina),
                                RegularnaCijena = regularnaCijena
                            });
                        }
                    }
                }
            }

            return Ok(new ReceiptResult
            {
                NazivProdavnice = storeName,
                Datum = date,
                PoslovnaJedinica = poslovnaJedinica, // ← dodaj
                Stavke = items
            });
        }

        // POST api/receipt/confirm
        [HttpPost("confirm")]
        [Authorize]
        public async Task<IActionResult> ConfirmReceipt([FromBody] ConfirmReceiptRequest request)
        {
            try
            {
                if (request.Stavke == null || !request.Stavke.Any())
                    return BadRequest("Nema stavki.");

                // Provjeri da li je račun već skeniran
                if (!string.IsNullOrEmpty(request.Iic))
                {
                    var alreadyScanned = await _db.ScannedReceipts
                        .AnyAsync(r => r.Iic == request.Iic);

                    if (alreadyScanned)
                        return Conflict("Ovaj račun je već skeniran.");

                    var accountIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    bool isGoogle = User.FindFirst("auth_provider")?.Value == "google";

                    _db.ScannedReceipts.Add(new ScannedReceipt
                    {
                        Iic = request.Iic,
                        SellerName = request.NazivProdavnice,
                        UserId = isGoogle ? null : accountIdClaim,
                        GoogleUserId = isGoogle ? accountIdClaim : null,
                        ScannedAt = DateTime.Now
                        // ItemCount se popunjava na kraju kad znamo updatedCount + unmatchedCount
                    });
                }

                // Pronađi prodavnicu — tačno podudaranje ili fuzzy (jedan sadrži drugi)
                Seller? seller = null;
                if (!string.IsNullOrWhiteSpace(request.NazivProdavnice))
                {
                    var nazivNorm = request.NazivProdavnice.Trim().ToUpper();
                    var sviSelleri = await _db.Sellers.ToListAsync();

                    // 1. Tačno podudaranje
                    seller = sviSelleri.FirstOrDefault(s =>
                        s.Name.Trim().ToUpper() == nazivNorm);

                    // 2. Fuzzy: naziv iz računa sadrži ime sellera ILI obrnuto
                    if (seller == null)
                        seller = sviSelleri.FirstOrDefault(s =>
                            nazivNorm.Contains(s.Name.Trim().ToUpper()) ||
                            s.Name.Trim().ToUpper().Contains(nazivNorm));

                    // 3. Ako ni fuzzy nije našao — ne kreiramo automatski, nastavimo bez sellera
                    //    (stavke idu u UnmatchedReceiptItems, admin može ručno mapirati)
                }

                // Pronađi ili kreiraj Store na osnovu PoslovnaJedinica
                int? storeId = null;
                if (!string.IsNullOrWhiteSpace(request.PoslovnaJedinica) && seller != null)
                {
                    var store = await _db.Stores
                        .FirstOrDefaultAsync(s =>
                            s.PoslovnaJedinica == request.PoslovnaJedinica &&
                            s.SellerId == seller.Id);

                    if (store == null)
                    {
                        store = new Store
                        {
                            SellerId = seller.Id,
                            PoslovnaJedinica = request.PoslovnaJedinica,
                            IsActive = true
                        };
                        _db.Stores.Add(store);
                        await _db.SaveChangesAsync();
                    }

                    storeId = store.Id;
                }

                // Parsiranje datuma kupovine sa računa
                // Format sa mapr.gov.me: "18.3.2026. 10:15:32" ili "18.3.2026 10:15:32"
                DateTime receiptDate = DateTime.Now;
                if (!string.IsNullOrWhiteSpace(request.Datum))
                {
                    var formats = new[]
                    {
                        // Format sa mapr.gov.me (kose crte): "20/11/2025 14:52"
                        "dd/MM/yyyy H:mm:ss", "dd/MM/yyyy H:mm",
                        "d/M/yyyy H:mm:ss",   "d/M/yyyy H:mm",
                        // Format sa tačkama (backup)
                        "d.M.yyyy. H:mm:ss",  "d.M.yyyy H:mm:ss",
                        "d.M.yyyy. H:mm",     "d.M.yyyy H:mm",
                        "dd.MM.yyyy. H:mm:ss","dd.MM.yyyy H:mm:ss",
                        "d.M.yyyy.",          "d.M.yyyy"
                    };
                    DateTime.TryParseExact(
                        request.Datum.Trim(), formats,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out receiptDate);

                    if (receiptDate == default) receiptDate = DateTime.Now;
                }

                int updatedCount = 0;
                int unmatchedCount = 0;

                // Provjeri da li su stavke za ovaj IIC već sačuvane (zaštita od duplikata)
                var iicItemsAlreadySaved = !string.IsNullOrEmpty(request.Iic) &&
                    await _db.UnmatchedReceiptItems.AnyAsync(u => u.ReceiptIic == request.Iic);

                // Pripremi sve nazive stavki odjednom
                var validneStavke = request.Stavke
                    .Where(s => s.CijenaPoKomadu > 0 && !string.IsNullOrWhiteSpace(s.Naziv))
                    .Select(s => new { Stavka = s, Naziv = System.Net.WebUtility.HtmlDecode(s.Naziv!.Trim()) })
                    .ToList();

                var sviNazivi = validneStavke.Select(s => s.Naziv).Distinct().ToList();

                // Batch učitaj sve mappinge — GroupBy rješava duplikate ReceiptName
                var rawMappings = await _db.ReceiptItemMappings
                    .Where(m => sviNazivi.Contains(m.ReceiptName))
                    .Select(m => new { m.ReceiptName, m.ProductId })
                    .ToListAsync();

                var mappings = rawMappings
                    .GroupBy(m => m.ReceiptName, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First().ProductId, StringComparer.OrdinalIgnoreCase);

                // Provjeri koji ProductId-evi iz mappinga su validni (postoje u Product tabeli)
                // Orphaned mappinzi (obrisani proizvod) se zadržavaju u dict-u da spriječe
                // duplikat insert, ali se preskaču pri insertu PriceHistory
                var mappingProductIds = mappings.Values.Distinct().ToList();
                var validMappingProductIds = await _db.Products
                    .Where(p => mappingProductIds.Contains(p.Id))
                    .Select(p => p.Id)
                    .ToHashSetAsync();

                // Batch učitaj ProductNameVariants za nazive koji nemaju mapping
                var naziviBezMappinga = sviNazivi.Where(n => !mappings.ContainsKey(n)).ToList();
                var variants = await _db.ProductNameVariants
                    .Where(v => naziviBezMappinga.Contains(v.Variant))
                    .Include(v => v.ProductName)
                        .ThenInclude(pn => pn.Products)
                    .ToListAsync();

                // Mapiraj naziv → productId za auto-matchovane
                var autoMatch = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                // Prati koja su originalna imena sa računa već obrađena (uključujući dijakritike)
                var matchedReceiptNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var variant in variants)
                {
                    var product = variant.ProductName.Products.FirstOrDefault();
                    if (product == null) continue;

                    // Pronađi originalni naziv sa računa koji je matchovao ovaj variant
                    // Koristimo StripDiacritics jer baza je AI (accent-insensitive),
                    // ali C# OrdinalIgnoreCase nije — npr. Š ≠ S u C#
                    var originalNaziv = naziviBezMappinga.FirstOrDefault(n =>
                        string.Equals(StripDiacritics(n), StripDiacritics(variant.Variant),
                            StringComparison.OrdinalIgnoreCase))
                        ?? variant.Variant;

                    if (!matchedReceiptNames.Contains(originalNaziv))
                    {
                        matchedReceiptNames.Add(originalNaziv);
                        autoMatch[originalNaziv] = product.Id;
                        _db.ReceiptItemMappings.Add(new ReceiptItemMapping
                        {
                            ReceiptName = originalNaziv,
                            ProductId = product.Id,
                            CreatedAt = DateTime.Now
                        });
                    }
                }

                // Drugi prolaz: normalizovano matchovanje za preostale neprepoznate nazive
                // Koristimo matchedReceiptNames (ne autoMatch) da uhvatimo i accent-mismatch slučajeve
                var josNeprepoznati = naziviBezMappinga.Where(n => !matchedReceiptNames.Contains(n)).ToList();
                foreach (var naziv in josNeprepoznati)
                {
                    var normalizedName = await _db.Database
                        .SqlQuery<string>($"SELECT dbo.NormalizeProductName({naziv}) AS Value")
                        .FirstOrDefaultAsync();

                    if (string.IsNullOrWhiteSpace(normalizedName)) continue;

                    var matchedVariant = await _db.ProductNameVariants
                        .Include(v => v.ProductName)
                            .ThenInclude(pn => pn.Products)
                        .FirstOrDefaultAsync(v => v.NormalizedVariant == normalizedName);

                    if (matchedVariant?.ProductName.Products.FirstOrDefault() is { } matchedProduct)
                    {
                        autoMatch[naziv] = matchedProduct.Id;
                        _db.ReceiptItemMappings.Add(new ReceiptItemMapping
                        {
                            ReceiptName = naziv,
                            ProductId = matchedProduct.Id,
                            CreatedAt = DateTime.Now
                        });
                    }
                }

                // Batch učitaj postojeće cijene za matchovane proizvode
                var sviMatchovaniProductIds = sviNazivi
                    .Select(n => mappings.ContainsKey(n) ? mappings[n] : autoMatch.GetValueOrDefault(n, 0))
                    .Where(id => id > 0)
                    .Distinct()
                    .ToList();

                // Duplikat-provjera po datumu KUPOVINE (ne unosu u bazu)
                var receiptDay = receiptDate.Date;
                var todayPricesList = seller != null
                    ? await _db.ProductSellerPriceHistories
                        .Where(h => sviMatchovaniProductIds.Contains(h.ProductId) &&
                                    h.SellerId == seller.Id &&
                                    h.StoreId == storeId &&
                                    h.TimeOfInsert >= receiptDay &&
                                    h.TimeOfInsert < receiptDay.AddDays(1))
                        .ToListAsync()
                    : new List<ProductSellerPriceHistory>();

                // Jedan zapis po ProductId za danas (ako ih ima više, uzmi najnoviji)
                var existingPrices = todayPricesList
                    .GroupBy(h => h.ProductId)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.TimeOfInsert).First());

                foreach (var item in validneStavke)
                {
                    var naziv = item.Naziv;
                    var stavka = item.Stavka;

                    decimal? popustPercent = null;
                    if (stavka.RegularnaCijena.HasValue && stavka.RegularnaCijena > 0
                        && stavka.RegularnaCijena > stavka.CijenaPoKomadu)
                    {
                        popustPercent = Math.Round(
                            (1 - stavka.CijenaPoKomadu / stavka.RegularnaCijena.Value) * 100, 2);
                    }

                    var finalProductId = mappings.ContainsKey(naziv)
                        ? mappings[naziv]
                        : autoMatch.GetValueOrDefault(naziv, 0);

                    // autoMatch IDs dolaze direktno iz Product tabele — uvijek validni
                    // Mappings IDs mogu biti orphaned (obrisani proizvod) — provjeri
                    var productIsValid = autoMatch.ContainsKey(naziv)
                        || validMappingProductIds.Contains(finalProductId);

                    var isMatched = finalProductId > 0 && productIsValid;

                    if (isMatched && seller != null)
                    {
                        if (existingPrices.TryGetValue(finalProductId, out var existingPrice)
                            && existingPrice.Price == stavka.CijenaPoKomadu)
                        {
                            // Isti dan, ista cijena — preskoči, nema smisla duplikovati
                        }
                        else
                        {
                            // Novi dan ili promijenjena cijena — upiši novi zapis
                            _db.ProductSellerPriceHistories.Add(new ProductSellerPriceHistory
                            {
                                ProductId = finalProductId,
                                SellerId = seller.Id,
                                StoreId = storeId,
                                Price = stavka.CijenaPoKomadu,
                                RegularPrice = stavka.RegularnaCijena,
                                SellerReportDropPercentage = popustPercent,
                                TimeOfInsert = receiptDate,
                                InsertDateTime = DateTime.Now,
                                IsActive = true,
                                Source = "receipt_scan"
                            });
                            updatedCount++;
                        }
                    }
                    else
                    {
                        unmatchedCount++;
                    }

                    // Čuvaj SVE stavke (i prepoznate i ne) za prikaz u istoriji
                    if (!string.IsNullOrEmpty(request.Iic) && !iicItemsAlreadySaved)
                    {
                        _db.UnmatchedReceiptItems.Add(new UnmatchedReceiptItem
                        {
                            ReceiptIic      = request.Iic,
                            NazivProdavnice = request.NazivProdavnice,
                            NazivStavke     = naziv,
                            CijenaPoKomadu  = stavka.CijenaPoKomadu,
                            CijenaUkupno    = stavka.CijenaUkupno,
                            RegularnaCijena = stavka.RegularnaCijena,
                            Popust          = popustPercent,
                            Kolicina        = stavka.Kolicina,
                            JedinicaMjere   = stavka.JedinicaMjere,
                            Datum           = receiptDate,
                            IsMatched       = isMatched,
                            MatchedProductId = isMatched ? finalProductId : null
                        });
                    }
                }

                var totalItems   = validneStavke.Count; // sve stavke sa računa
                var totalAmount  = validneStavke.Sum(s => s.Stavka.CijenaUkupno);
                var pointsEarned = totalItems; // 1 poen po svakom proizvodu sa računa

                if (!string.IsNullOrEmpty(request.Iic))
                {
                    var scanned = _db.ScannedReceipts.Local
                        .FirstOrDefault(r => r.Iic == request.Iic);
                    if (scanned != null)
                    {
                        scanned.ItemCount   = totalItems;
                        scanned.TotalAmount = totalAmount;
                    }

                    var accountIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    bool isGoogle = User.FindFirst("auth_provider")?.Value == "google";

                    if (!string.IsNullOrEmpty(accountIdClaim) && pointsEarned > 0)
                    {
                        _db.UserPoints.Add(new UserPoints
                        {
                            AccountId    = isGoogle ? null : (int.TryParse(accountIdClaim, out var aid) ? aid : (int?)null),
                            GoogleUserId = isGoogle ? accountIdClaim : null,
                            Points       = pointsEarned,
                            Source       = "receipt_scan",
                            ReferenceId  = request.Iic,
                            CreatedAt    = DateTime.Now
                        });
                    }
                }

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    Message      = $"Hvala! Osvježeno {updatedCount} cijena, {unmatchedCount} čeka na matchovanje.",
                    UpdatedCount = updatedCount,
                    UnmatchedCount = unmatchedCount,
                    PointsEarned = pointsEarned
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Greška pri obradi računa IIC={Iic}", request.Iic);
                return StatusCode(500, new { error = "Greška pri obradi računa." });
            }
        }


        private static string StripDiacritics(string text)
        {
            var normalized = text.Normalize(System.Text.NormalizationForm.FormD);
            return new string(normalized
                .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                            != System.Globalization.UnicodeCategory.NonSpacingMark)
                .ToArray());
        }

        private decimal ParseCijena(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0;
            s = s.Replace("EUR", "")
                 .Replace("\u00a0", "")
                 .Replace(" ", "")
                 .Replace(",", ".")
                 .Trim();
            decimal.TryParse(s, NumberStyles.Any,
                CultureInfo.InvariantCulture, out var val);
            return val;
        }

        private static string? ExtractJedinica(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            // Traži poznate jedinice mjere u stringu
            var low = s.ToLowerInvariant();
            if (low.Contains("kg")) return "kg";
            if (low.Contains(" g") || low.EndsWith("g")) return "g";
            if (low.Contains("kom")) return "kom";
            if (low.Contains(" l") || low.EndsWith(" l")) return "l";
            if (low.Contains("ml")) return "ml";
            // Ako nema jedinice ali ima decimalu → vjerovatno kg
            if (s.Contains(',') || s.Contains('.')) return "kg";
            return "kom";
        }

        private decimal ParseKolicina(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 1;
            // Izvuci samo numerički dio — podržava "0.340 kg", "1 kom", "2", "1.340"
            var match = System.Text.RegularExpressions.Regex.Match(s.Trim(), @"[\d]+[,\.]?[\d]*");
            if (!match.Success) return 1;
            var numStr = match.Value.Replace(',', '.');
            decimal.TryParse(numStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var val);
            return val > 0 ? val : 1;
        }
    }

    public class ParseReceiptRequest
    {
        public string Html { get; set; } = "";
    }

    public class ConfirmReceiptRequest
    {
        public string? NazivProdavnice { get; set; }
        public string? Iic { get; set; }
        public string? PoslovnaJedinica { get; set; }
        public string? Datum { get; set; } // datum kupovine sa računa (format sa mapr.gov.me)
        public List<ReceiptItemDto> Stavke { get; set; } = new();
    }

    public class ReceiptItemDto
    {
        public string? Naziv { get; set; }
        public decimal CijenaPoKomadu { get; set; }
        public decimal CijenaUkupno { get; set; }
        public decimal Kolicina { get; set; }
        public string? JedinicaMjere { get; set; } // "kg", "kom", "l", itd.
        public decimal? RegularnaCijena { get; set; }
    }

    public class ReceiptResult
    {
        public string? NazivProdavnice { get; set; }
        public string? Datum { get; set; }
        public string? PoslovnaJedinica { get; set; } // ← dodaj
        public List<ReceiptItemDto> Stavke { get; set; } = new();
    }
}
