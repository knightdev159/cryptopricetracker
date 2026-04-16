namespace CryptoPriceTracker.Api.Services
{
    /// <summary>
    /// Abstraction for the crypto price fetching and persistence service.
    /// Enables testability and adherence to the Dependency Inversion Principle.
    /// </summary>
    public interface ICryptoPriceService
    {
        Task UpdatePricesAsync();
    }
}
