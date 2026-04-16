using Microsoft.EntityFrameworkCore;
using CryptoPriceTracker.Api.Models;

namespace CryptoPriceTracker.Api.Data
{
    public class ApplicationDbContext : DbContext
    {
        public DbSet<CryptoAsset> CryptoAssets { get; set; } = null!;
        public DbSet<CryptoPriceHistory> CryptoPriceHistories { get; set; } = null!;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Seed with CoinGecko-verified coin IDs
            modelBuilder.Entity<CryptoAsset>().HasData(
                new CryptoAsset { Id = 1, Name = "Bitcoin", Symbol = "BTC", ExternalId = "bitcoin" },
                new CryptoAsset { Id = 2, Name = "Ethereum", Symbol = "ETH", ExternalId = "ethereum" },
                new CryptoAsset { Id = 3, Name = "Solana", Symbol = "SOL", ExternalId = "solana" },
                new CryptoAsset { Id = 4, Name = "Cardano", Symbol = "ADA", ExternalId = "cardano" },
                new CryptoAsset { Id = 5, Name = "XRP", Symbol = "XRP", ExternalId = "ripple" },
                new CryptoAsset { Id = 6, Name = "Dogecoin", Symbol = "DOGE", ExternalId = "dogecoin" },
                new CryptoAsset { Id = 7, Name = "Polkadot", Symbol = "DOT", ExternalId = "polkadot" }
            );

            modelBuilder.Entity<CryptoPriceHistory>()
                .HasOne(h => h.CryptoAsset)
                .WithMany(a => a.PriceHistory)
                .HasForeignKey(h => h.CryptoAssetId);
        }
    }
}