using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CryptoPriceTracker.Api.HealthChecks
{
    /// <summary>
    /// Verifies CoinGecko API is reachable by hitting its /ping endpoint.
    /// </summary>
    public class CoinGeckoHealthCheck : IHealthCheck
    {
        private readonly HttpClient _httpClient;

        public CoinGeckoHealthCheck(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    "https://api.coingecko.com/api/v3/ping", cancellationToken);

                return response.IsSuccessStatusCode
                    ? HealthCheckResult.Healthy("CoinGecko API is reachable.")
                    : HealthCheckResult.Degraded($"CoinGecko returned {response.StatusCode}.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("CoinGecko API is unreachable.", ex);
            }
        }
    }
}
