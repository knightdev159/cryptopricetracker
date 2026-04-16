using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using CryptoPriceTracker.Api.Data;
using CryptoPriceTracker.Api.Models;
using CryptoPriceTracker.Api.Validators;

namespace CryptoPriceTracker.Api.Services
{
    public class CryptoPriceService : ICryptoPriceService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly HttpClient _httpClient;
        private readonly IPriceValidator _validator;
        private readonly ILogger<CryptoPriceService> _logger;

        // CoinGecko /coins/markets returns price, icon, name, symbol in a single call
        private const string CoinGeckoBaseUrl = "https://api.coingecko.com/api/v3";

        public CryptoPriceService(
            ApplicationDbContext dbContext,
            HttpClient httpClient,
            IPriceValidator validator,
            ILogger<CryptoPriceService> logger)
        {
            _dbContext = dbContext;
            _httpClient = httpClient;
            _validator = validator;
            _logger = logger;

            // CoinGecko free API requires User-Agent and Accept headers
            if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent"))
            {
                _httpClient.DefaultRequestHeaders.Add("User-Agent", "CryptoPriceTracker/1.0");
            }
            if (!_httpClient.DefaultRequestHeaders.Contains("Accept"))
            {
                _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
            }
        }

        /// <summary>
        /// Fetches latest prices and icons from CoinGecko for all seeded assets,
        /// validates data, prevents duplicates, and saves to DB.
        /// </summary>
        public async Task UpdatePricesAsync()
        {
            var cryptoAssets = await _dbContext.CryptoAssets
                .Include(a => a.PriceHistory)
                .ToListAsync();

            if (!cryptoAssets.Any())
            {
                _logger.LogWarning("No crypto assets found in database. Seed the database first.");
                return;
            }

            // Build comma-separated ID list dynamically from DB assets
            var coinIds = string.Join(",", cryptoAssets.Select(a => a.ExternalId));
            var requestUrl = $"{CoinGeckoBaseUrl}/coins/markets?vs_currency=usd&ids={coinIds}&order=market_cap_desc&sparkline=false";

            var response = await _httpClient.GetAsync(requestUrl);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogError("CoinGecko API returned {StatusCode}: {Body}", response.StatusCode, errorBody);
                throw new HttpRequestException($"CoinGecko API error: {response.StatusCode}");
            }

            var json = await response.Content.ReadAsStringAsync();

            // CoinGecko /coins/markets returns an array of coin objects
            var marketData = JsonSerializer.Deserialize<List<CoinGeckoMarketItem>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (marketData == null || !marketData.Any())
            {
                _logger.LogWarning("CoinGecko returned empty market data.");
                return;
            }

            var now = DateTime.UtcNow;

            foreach (var asset in cryptoAssets)
            {
                var coinData = marketData.FirstOrDefault(m =>
                    string.Equals(m.Id, asset.ExternalId, StringComparison.OrdinalIgnoreCase));

                if (coinData == null)
                {
                    _logger.LogWarning("No market data found for {ExternalId}. Skipping.", asset.ExternalId);
                    continue;
                }

                // Update asset icon URL from CoinGecko
                if (!string.IsNullOrEmpty(coinData.Image))
                {
                    asset.IconUrl = coinData.Image;
                }

                var existingHistory = asset.PriceHistory?.ToList() ?? new List<CryptoPriceHistory>();

                // Use PriceValidator to check if we should save this price
                // Prevents duplicates: same date + same price = skip
                if (!_validator.ShouldSavePrice(coinData.CurrentPrice, now, existingHistory))
                {
                    _logger.LogInformation("Skipping {Name}: price already recorded or invalid.", asset.Name);
                    continue;
                }

                var priceHistory = new CryptoPriceHistory
                {
                    CryptoAssetId = asset.Id,
                    Price = coinData.CurrentPrice,
                    Currency = "usd",
                    Date = now
                };

                _dbContext.CryptoPriceHistories.Add(priceHistory);
                _logger.LogInformation("Saved price {Price} USD for {Name}.", coinData.CurrentPrice, asset.Name);
            }

            await _dbContext.SaveChangesAsync();
        }
    }

    /// <summary>
    /// DTO matching CoinGecko /coins/markets response structure.
    /// Only maps the fields we need; extra fields are ignored by the deserializer.
    /// </summary>
    public class CoinGeckoMarketItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("symbol")]
        public string Symbol { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("image")]
        public string Image { get; set; } = string.Empty;

        [JsonPropertyName("current_price")]
        public decimal CurrentPrice { get; set; }
    }
}