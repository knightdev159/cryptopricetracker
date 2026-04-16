using CryptoPriceTracker.Api.Models;

namespace CryptoPriceTracker.Api.Validators
{
    public class PriceValidator : IPriceValidator
    {
        /// <summary>
        /// Determines whether a new price entry should be saved.
        /// Returns false if price is invalid (<=0) or if an identical entry already exists for the same date.
        /// </summary>
        public bool ShouldSavePrice(decimal newPrice, DateTime date, List<CryptoPriceHistory> history)
        {
            if (newPrice <= 0) return false;
            return !history.Any(h => h.Date.Date == date.Date && h.Price == newPrice);
        }
    }
}