using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using CryptoPriceTracker.Api.Data;
using CryptoPriceTracker.Api.Models;
using CryptoPriceTracker.Api.Services;
using CryptoPriceTracker.Api.Validators;

namespace CryptoPriceTracker.Tests
{
    public class CryptoPriceServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly PriceValidator _validator;
        private readonly Mock<ILogger<CryptoPriceService>> _loggerMock;

        public CryptoPriceServiceTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _dbContext = new ApplicationDbContext(options);
            _validator = new PriceValidator();
            _loggerMock = new Mock<ILogger<CryptoPriceService>>();

            // Seed test data
            _dbContext.CryptoAssets.Add(new CryptoAsset
            {
                Id = 1, Name = "Bitcoin", Symbol = "BTC", ExternalId = "bitcoin"
            });
            _dbContext.CryptoAssets.Add(new CryptoAsset
            {
                Id = 2, Name = "Ethereum", Symbol = "ETH", ExternalId = "ethereum"
            });
            _dbContext.SaveChanges();
        }

        public void Dispose()
        {
            _dbContext.Database.EnsureDeleted();
            _dbContext.Dispose();
        }

        private HttpClient CreateMockHttpClient(HttpStatusCode statusCode, string responseBody)
        {
            var handlerMock = new Mock<HttpMessageHandler>();
            handlerMock.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(new HttpResponseMessage
                {
                    StatusCode = statusCode,
                    Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
                });

            return new HttpClient(handlerMock.Object);
        }

        [Fact]
        public async Task UpdatePricesAsync_SuccessfulResponse_SavesPricesToDb()
        {
            // Arrange: mock CoinGecko /coins/markets response
            var marketResponse = new[]
            {
                new { id = "bitcoin", symbol = "btc", name = "Bitcoin", image = "https://example.com/btc.png", current_price = 65000.50m },
                new { id = "ethereum", symbol = "eth", name = "Ethereum", image = "https://example.com/eth.png", current_price = 3200.75m }
            };

            var httpClient = CreateMockHttpClient(HttpStatusCode.OK, JsonSerializer.Serialize(marketResponse));
            var service = new CryptoPriceService(_dbContext, httpClient, _validator, _loggerMock.Object);

            // Act
            await service.UpdatePricesAsync();

            // Assert
            var histories = await _dbContext.CryptoPriceHistories.ToListAsync();
            Assert.Equal(2, histories.Count);
            Assert.Contains(histories, h => h.CryptoAssetId == 1 && h.Price == 65000.50m);
            Assert.Contains(histories, h => h.CryptoAssetId == 2 && h.Price == 3200.75m);
        }

        [Fact]
        public async Task UpdatePricesAsync_SuccessfulResponse_UpdatesIconUrl()
        {
            var marketResponse = new[]
            {
                new { id = "bitcoin", symbol = "btc", name = "Bitcoin", image = "https://example.com/btc.png", current_price = 65000m },
                new { id = "ethereum", symbol = "eth", name = "Ethereum", image = "https://example.com/eth.png", current_price = 3200m }
            };

            var httpClient = CreateMockHttpClient(HttpStatusCode.OK, JsonSerializer.Serialize(marketResponse));
            var service = new CryptoPriceService(_dbContext, httpClient, _validator, _loggerMock.Object);

            await service.UpdatePricesAsync();

            var btc = await _dbContext.CryptoAssets.FindAsync(1);
            var eth = await _dbContext.CryptoAssets.FindAsync(2);
            Assert.Equal("https://example.com/btc.png", btc!.IconUrl);
            Assert.Equal("https://example.com/eth.png", eth!.IconUrl);
        }

        [Fact]
        public async Task UpdatePricesAsync_ApiReturnsError_ThrowsHttpRequestException()
        {
            var httpClient = CreateMockHttpClient(HttpStatusCode.TooManyRequests, "{\"error\":\"rate limit\"}");
            var service = new CryptoPriceService(_dbContext, httpClient, _validator, _loggerMock.Object);

            await Assert.ThrowsAsync<HttpRequestException>(() => service.UpdatePricesAsync());
        }

        [Fact]
        public async Task UpdatePricesAsync_EmptyResponse_DoesNotSave()
        {
            var httpClient = CreateMockHttpClient(HttpStatusCode.OK, "[]");
            var service = new CryptoPriceService(_dbContext, httpClient, _validator, _loggerMock.Object);

            await service.UpdatePricesAsync();

            var histories = await _dbContext.CryptoPriceHistories.ToListAsync();
            Assert.Empty(histories);
        }

        [Fact]
        public async Task UpdatePricesAsync_DuplicatePrice_SkipsSave()
        {
            // Pre-populate a price entry for today
            var today = DateTime.UtcNow;
            _dbContext.CryptoPriceHistories.Add(new CryptoPriceHistory
            {
                CryptoAssetId = 1, Price = 65000m, Date = today, Currency = "usd"
            });
            await _dbContext.SaveChangesAsync();

            var marketResponse = new[]
            {
                new { id = "bitcoin", symbol = "btc", name = "Bitcoin", image = "https://example.com/btc.png", current_price = 65000m },
                new { id = "ethereum", symbol = "eth", name = "Ethereum", image = "https://example.com/eth.png", current_price = 3200m }
            };

            var httpClient = CreateMockHttpClient(HttpStatusCode.OK, JsonSerializer.Serialize(marketResponse));
            var service = new CryptoPriceService(_dbContext, httpClient, _validator, _loggerMock.Object);

            await service.UpdatePricesAsync();

            // Bitcoin should not get a second entry (same date + same price)
            // Ethereum should get one new entry
            var btcHistories = await _dbContext.CryptoPriceHistories.Where(h => h.CryptoAssetId == 1).ToListAsync();
            var ethHistories = await _dbContext.CryptoPriceHistories.Where(h => h.CryptoAssetId == 2).ToListAsync();
            Assert.Single(btcHistories);
            Assert.Single(ethHistories);
        }

        [Fact]
        public async Task UpdatePricesAsync_SetsCurrencyToUsd()
        {
            var marketResponse = new[]
            {
                new { id = "bitcoin", symbol = "btc", name = "Bitcoin", image = "", current_price = 65000m },
                new { id = "ethereum", symbol = "eth", name = "Ethereum", image = "", current_price = 3200m }
            };

            var httpClient = CreateMockHttpClient(HttpStatusCode.OK, JsonSerializer.Serialize(marketResponse));
            var service = new CryptoPriceService(_dbContext, httpClient, _validator, _loggerMock.Object);

            await service.UpdatePricesAsync();

            var histories = await _dbContext.CryptoPriceHistories.ToListAsync();
            Assert.All(histories, h => Assert.Equal("usd", h.Currency));
        }
    }
}
