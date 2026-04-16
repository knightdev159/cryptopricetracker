using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CryptoPriceTracker.Api.Services;
using CryptoPriceTracker.Api.Data;
using CryptoPriceTracker.Api.Models;

namespace CryptoPriceTracker.Api.Controllers
{
    [ApiController]
    [Route("api/crypto")]
    public class CryptoController : ControllerBase
    {
        private readonly ICryptoPriceService _service;
        private readonly ApplicationDbContext _db;
        private readonly ILogger<CryptoController> _logger;

        public CryptoController(
            ICryptoPriceService service,
            ApplicationDbContext db,
            ILogger<CryptoController> logger)
        {
            _service = service;
            _db = db;
            _logger = logger;
        }

        /// <summary>
        /// Triggers a price update by fetching latest data from CoinGecko
        /// and saving it to the database.
        /// </summary>
        [HttpPost("update-prices")]
        public async Task<IActionResult> UpdatePrices()
        {
            try
            {
                await _service.UpdatePricesAsync();
                return Ok(new { success = true, message = "Prices updated successfully." });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to fetch prices from CoinGecko.");
                return StatusCode(502, new { success = false, message = "Failed to fetch prices from CoinGecko API." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during price update.");
                return StatusCode(500, new { success = false, message = "An unexpected error occurred." });
            }
        }

        /// <summary>
        /// Returns the most recent price per crypto asset, including previous price
        /// and percentage change for trend visualization.
        /// </summary>
        [HttpGet("latest-prices")]
        public async Task<IActionResult> GetLatestPrices()
        {
            try
            {
                var assets = await _db.CryptoAssets
                    .Include(a => a.PriceHistory)
                    .ToListAsync();

                // Assumption: We compute trend by comparing the two most recent price entries.
                // If only one entry exists, trend is "stable" (no change).
                // PriceHistory is included for sparkline chart rendering on the frontend.
                var result = assets.Select(asset =>
                {
                    var orderedHistory = asset.PriceHistory
                        .OrderByDescending(p => p.Date)
                        .ToList();

                    var latest = orderedHistory.FirstOrDefault();
                    var previous = orderedHistory.Skip(1).FirstOrDefault();

                    decimal percentChange = 0;
                    string trend = "stable";

                    if (latest != null && previous != null && previous.Price != 0)
                    {
                        percentChange = Math.Round(((latest.Price - previous.Price) / previous.Price) * 100, 2);
                        trend = percentChange > 0 ? "up" : percentChange < 0 ? "down" : "stable";
                    }

                    return new CryptoLatestPriceDto
                    {
                        Id = asset.Id,
                        Name = asset.Name,
                        Symbol = asset.Symbol,
                        ExternalId = asset.ExternalId,
                        IconUrl = asset.IconUrl,
                        CurrentPrice = latest?.Price ?? 0,
                        Currency = latest?.Currency ?? "usd",
                        LastUpdated = latest?.Date,
                        PreviousPrice = previous?.Price,
                        PercentChange = percentChange,
                        Trend = trend,
                        PriceHistory = orderedHistory
                            .Take(10)
                            .OrderBy(p => p.Date)
                            .Select(p => new PricePointDto { Date = p.Date, Price = p.Price })
                            .ToList()
                    };
                })
                .OrderByDescending(a => a.CurrentPrice)
                .ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve latest prices.");
                return StatusCode(500, new { success = false, message = "Failed to retrieve prices." });
            }
        }
    }
}