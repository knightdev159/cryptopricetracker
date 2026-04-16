using CryptoPriceTracker.Api.Models;
using CryptoPriceTracker.Api.Validators;

namespace CryptoPriceTracker.Tests
{
    public class PriceValidatorTests
    {
        private readonly PriceValidator _validator = new();

        [Fact]
        public void ShouldSavePrice_ValidPrice_NoHistory_ReturnsTrue()
        {
            var result = _validator.ShouldSavePrice(50000m, DateTime.UtcNow, new List<CryptoPriceHistory>());
            Assert.True(result);
        }

        [Fact]
        public void ShouldSavePrice_ZeroPrice_ReturnsFalse()
        {
            var result = _validator.ShouldSavePrice(0m, DateTime.UtcNow, new List<CryptoPriceHistory>());
            Assert.False(result);
        }

        [Fact]
        public void ShouldSavePrice_NegativePrice_ReturnsFalse()
        {
            var result = _validator.ShouldSavePrice(-100m, DateTime.UtcNow, new List<CryptoPriceHistory>());
            Assert.False(result);
        }

        [Fact]
        public void ShouldSavePrice_DuplicateSameDateSamePrice_ReturnsFalse()
        {
            var today = DateTime.UtcNow;
            var history = new List<CryptoPriceHistory>
            {
                new CryptoPriceHistory { Price = 50000m, Date = today }
            };

            var result = _validator.ShouldSavePrice(50000m, today, history);
            Assert.False(result);
        }

        [Fact]
        public void ShouldSavePrice_SameDateDifferentPrice_ReturnsTrue()
        {
            var today = DateTime.UtcNow;
            var history = new List<CryptoPriceHistory>
            {
                new CryptoPriceHistory { Price = 49000m, Date = today }
            };

            // Different price on the same date should be saved (price changed)
            var result = _validator.ShouldSavePrice(50000m, today, history);
            Assert.True(result);
        }

        [Fact]
        public void ShouldSavePrice_DifferentDateSamePrice_ReturnsTrue()
        {
            var yesterday = DateTime.UtcNow.AddDays(-1);
            var history = new List<CryptoPriceHistory>
            {
                new CryptoPriceHistory { Price = 50000m, Date = yesterday }
            };

            var result = _validator.ShouldSavePrice(50000m, DateTime.UtcNow, history);
            Assert.True(result);
        }

        [Fact]
        public void ShouldSavePrice_VerySmallValidPrice_ReturnsTrue()
        {
            // Edge case: very small but positive price (e.g., meme coins)
            var result = _validator.ShouldSavePrice(0.000001m, DateTime.UtcNow, new List<CryptoPriceHistory>());
            Assert.True(result);
        }

        [Fact]
        public void ShouldSavePrice_MultipleHistoryEntries_ChecksAllDates()
        {
            var today = DateTime.UtcNow;
            var history = new List<CryptoPriceHistory>
            {
                new CryptoPriceHistory { Price = 48000m, Date = today.AddDays(-2) },
                new CryptoPriceHistory { Price = 49000m, Date = today.AddDays(-1) },
                new CryptoPriceHistory { Price = 50000m, Date = today }
            };

            // Same price as today's entry → should not save
            var result = _validator.ShouldSavePrice(50000m, today, history);
            Assert.False(result);
        }
    }
}