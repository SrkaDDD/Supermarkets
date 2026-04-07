using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SUPERMARKETS.Infrastructure.Data;

namespace SUPERMARKETS.Api.Services
{
    public class DiscountUpdateService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<DiscountUpdateService> _logger;

        public DiscountUpdateService(
            IServiceProvider services,
            ILogger<DiscountUpdateService> logger)
        {
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await UpdateDiscounts();
                    _logger.LogInformation("LowestDiscountPercent updated: {time}", DateTime.Now);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Greška pri update LowestDiscountPercent");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }

        private async Task UpdateDiscounts()
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SupermarketsContext>();

            // Učitaj samo diskontovane redove (5 kolona) — ne cijele price historije
            var priceData = await db.ProductSellerPriceHistories
                .Where(h => h.Product.Status == true
                         && h.RegularPrice.HasValue && h.RegularPrice > 0 && h.RegularPrice > h.Price)
                .Select(h => new
                {
                    h.ProductId,
                    h.SellerId,
                    h.Price,
                    RegularPrice = h.RegularPrice!.Value,
                    h.TimeOfInsert
                })
                .ToListAsync();

            // Izračunaj popust po proizvodu u memoriji (isti algoritam kao ranije)
            var discountByProduct = priceData
                .GroupBy(h => h.ProductId)
                .ToDictionary(
                    g => g.Key,
                    g => g.GroupBy(h => h.SellerId)
                          .Select(sg => sg.OrderByDescending(h => h.TimeOfInsert).First())
                          .OrderBy(h => h.Price)
                          .Select(h => (decimal)(h.RegularPrice - h.Price) / h.RegularPrice * 100)
                          .FirstOrDefault()
                );

            var products = await db.Products.Where(p => p.Status == true).ToListAsync();
            foreach (var product in products)
            {
                var pct = discountByProduct.GetValueOrDefault(product.Id);
                product.LowestDiscountPercent = pct > 0 ? pct : null;
            }

            await db.SaveChangesAsync();
        }
    }
}