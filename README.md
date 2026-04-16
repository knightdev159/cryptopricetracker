# Crypto Price Tracker – Full Stack Developer Challenge

## 📋 Objective

This challenge is designed to evaluate your skills as a full stack developer using .NET 6 (C#), Entity Framework Core, Razor Pages, and REST API integration.

You'll be working with a project that simulates tracking cryptocurrency prices using the CoinGecko API.

---

## 🧠 What You Need to Do

### ✅ 1. Fix the Service Logic

- Open `CryptoPriceService.cs` and fix the logic so it correctly:
  - Fetches coin data from CoinGecko for all existing coins  
    Documentation: https://docs.coingecko.com/v3.0.1/reference/introduction
  - Handles async operations properly
  - Prevents duplicate entries
  - Saves the results to the SQLite database

  ⚠️ If you encounter duplicate entries or errors from the CoinGecko API, decide how to handle them.  
  You're free to choose the best approach — just make sure you explain your reasoning in a short code comment.

  ⚠️ Some files may have outdated or incorrect `namespace` declarations. Please review and update them as needed to ensure consistency across the project.

### ✅ 2. Complete the Controller

- Open `CryptoController.cs` and:
  - Complete the `POST /api/crypto/update-prices` endpoint
  - Add a `GET /api/crypto/latest-prices` endpoint to return the most recent price per asset. All available cryptocoins must be saved.

### ✅ 3. Test the Razor Frontend

- The view in `/Views/Home/Index.cshtml` includes a button to call the API.
- Ensure that the interface provides clear feedback to the user indicating whether the update succeeded or failed.

### ✅ 4. Create the Frontend Visualization in `Index.cshtml`

Build a clean and user-friendly visualization directly in the existing Razor view:  
**`/Views/Home/Index.cshtml`**

This page must:

- Display **each cryptocurrency asset** with at least the following fields:
  - ✅ **Name**
  - ✅ **Symbol**
  - ✅ **Current Price**
  - ✅ **Currency**
  - ✅ **Icon**
    - Add the `IconUrl` property to the `CryptoAsset` model
    - Retrieve the image url from CoinGecko
    - Save it to the database
  - ✅ **Last Updated**
    - This value must be converted to the client's local timezone using JavaScript
  - ✅ **Trend**
    - Add a visual indicator showing whether the price has increased, decreased, or stayed the same compared to the previous saved price (e.g., 🔼, 🔽, ➖)
    - Optionally, include the percentage change

- Use the existing "Update Prices" button to trigger the API and refresh the data displayed in the view.

> 🎯 **Goal:** The user should be able to open the page, see the most recent cryptocurrency data clearly presented, and update it with one click.

> 💡 Bonus points for improved UI, animations, or anything that enhances clarity and usability.

### ✅ 5. Add Improvements

- Add validation logic or error handling where needed
- Create unit tests for validator or service logic

---

## ⚙️ How to Run the Project

1. Make sure you have **.NET 6 SDK** installed.
2. Navigate to the API project folder:
   ```bash
   cd CryptoPriceTracker.Api
   ```
3. Restore dependencies:
   ```bash
   dotnet restore
   ```
4. Install the EF Core CLI tool (if not already installed):
   ```bash
   dotnet tool install --global dotnet-ef --version 6.0.0
   ```
5. Generate migrations and update the database:
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```
6. Run the project:
   ```bash
   dotnet run
   ```
7. Navigate to `http://localhost:5000` to test the Razor page.
8. Swagger UI is available at `http://localhost:5000/swagger`.

---

## 🧪 Testing

Unit tests are in the `CryptoPriceTracker.Tests` project (xUnit + Moq + EF InMemory).

To run all 14 tests:
```bash
cd CryptoPriceTracker.Tests
dotnet test --verbosity normal
```

Tests cover:
- **PriceValidator** (8 tests): zero/negative/valid prices, duplicate detection, edge cases
- **CryptoPriceService** (6 tests): successful fetch & save, icon URL updates, API error handling, empty responses, duplicate skipping, currency validation

---

## 💬 Assumptions and Decisions

1. **CoinGecko API endpoint**: Used `/coins/markets` instead of `/simple/price` because it returns price, icon, name, and symbol in a single call — more efficient and provides all required data.

2. **Duplicate prevention**: A price entry is considered a duplicate if the same asset has an entry on the same calendar date with the same price. Different prices on the same day are allowed (price can change intraday). This logic lives in `PriceValidator.ShouldSavePrice()`.

3. **Additional coins**: Added Solana, Cardano, XRP, Dogecoin, and Polkadot to the seed data alongside Bitcoin and Ethereum. All IDs are verified against CoinGecko's API.

4. **Trend calculation**: Trend is computed by comparing the two most recent price history entries. If only one entry exists, trend defaults to "stable".

5. **User-Agent header**: CoinGecko's free API requires a `User-Agent` header. Added `CryptoPriceTracker/1.0` to avoid 403/429 responses.

6. **Architecture**: Kept the existing single-project structure since the scope is small. Applied SOLID principles via interface abstractions (`ICryptoPriceService`, `IPriceValidator`) for testability and extensibility.

7. **Frontend**: Used Tailwind CSS via CDN for styling. All timestamps are converted to the client's local timezone using JavaScript `toLocaleString()`.

---

## 🚀 Improvements Beyond Requirements

The following enhancements were added to demonstrate production-ready thinking:

### Interface Abstractions (SOLID)
- Extracted `ICryptoPriceService` and `IPriceValidator` interfaces
- Controller and service depend on abstractions, not concrete types
- Enables easier unit testing and future implementation swaps

### Polly Retry + Circuit Breaker
- 3 retries with exponential backoff (2s → 4s → 8s) for transient HTTP errors and 429 rate limits
- Circuit breaker opens after 5 consecutive failures, 30s recovery window
- Configured via typed `HttpClient` in `Program.cs`

### Response DTOs
- Replaced anonymous types with `CryptoLatestPriceDto` and `PricePointDto`
- Cleaner Swagger documentation and better serialization control
- Includes last 10 price history entries per asset for sparkline charts

### Sparkline Charts (Chart.js)
- Each crypto card displays a mini line chart of recent price history
- Color-coded by trend: green (up), red (down), gray (stable)
- Smooth curves with gradient fill, hover tooltip shows formatted price

### Auto-Refresh with Countdown
- Toggle button enables 60-second auto-refresh cycle
- Visible countdown timer; preference persisted in `localStorage`

### Health Check Endpoint
- `GET /health` verifies SQLite database connectivity and CoinGecko API reachability
- Uses ASP.NET Core health checks infrastructure

### GitHub Actions CI
- `.github/workflows/ci.yml` runs build + test on every push and PR
- Targets .NET 6 on ubuntu-latest

---

## 📝 Notes

- 🔸 **Do not include generated migrations or database files in your submission.**
- The project uses SQLite via EF Core for simplicity.
- CoinGecko API is public and doesn't require authentication for basic price lookups.
- The crypto icon should be retrieved from the CoinGecko API.

---

## 🧾 Deliverables Checklist

Before submitting your solution, please ensure the following items are completed:

- [x] `CryptoPriceService.cs` fetches, saves, and avoids duplicates correctly
- [x] `namespace` declarations are consistent and correct across all files
- [x] `POST /api/crypto/update-prices` endpoint is functional
- [x] `GET /api/crypto/latest-prices` endpoint returns most recent prices
- [x] `IconUrl` property added to `CryptoAsset` model and stored in DB
- [x] Razor page (`Index.cshtml`) includes:
  - [x] Name
  - [x] Symbol
  - [x] Current Price and currency
  - [x] Icon
  - [x] Last Updated (adjusted to client timezone)
  - [x] Trend (up/down indicator and optional percentage change)
- [x] Button updates data and refreshes the view
- [x] Clear UI feedback after update attempts (success/failure)
- [x] Validation/error handling is implemented where needed
- [x] At least one unit test demonstrates validation or service logic
- [x] Comments provided for any assumptions or technical decisions

---

Good luck, and thank you for taking the time to complete this challenge!