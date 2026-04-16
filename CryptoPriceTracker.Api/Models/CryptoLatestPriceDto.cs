namespace CryptoPriceTracker.Api.Models
{
    /// <summary>
    /// Response DTO for the GET /api/crypto/latest-prices endpoint.
    /// Using a typed DTO instead of anonymous types gives cleaner Swagger docs
    /// and better serialization control.
    /// </summary>
    public class CryptoLatestPriceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public string ExternalId { get; set; } = string.Empty;
        public string? IconUrl { get; set; }
        public decimal CurrentPrice { get; set; }
        public string Currency { get; set; } = "usd";
        public DateTime? LastUpdated { get; set; }
        public decimal? PreviousPrice { get; set; }
        public decimal PercentChange { get; set; }
        public string Trend { get; set; } = "stable";

        /// <summary>
        /// Last N price entries for sparkline chart rendering.
        /// </summary>
        public List<PricePointDto> PriceHistory { get; set; } = new();
    }

    /// <summary>
    /// Lightweight DTO for a single price data point (used in sparkline charts).
    /// </summary>
    public class PricePointDto
    {
        public DateTime Date { get; set; }
        public decimal Price { get; set; }
    }
}
