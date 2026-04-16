using CryptoPriceTracker.Api.Models;

namespace CryptoPriceTracker.Api.Validators
{
    /// <summary>
    /// Abstraction for price validation logic.
    /// Allows swapping validation strategies without modifying consumers.
    /// </summary>
    public interface IPriceValidator
    {
        bool ShouldSavePrice(decimal newPrice, DateTime date, List<CryptoPriceHistory> history);
    }
}
