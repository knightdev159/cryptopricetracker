using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using CryptoPriceTracker.Api.Data;
using CryptoPriceTracker.Api.HealthChecks;
using CryptoPriceTracker.Api.Services;
using CryptoPriceTracker.Api.Validators;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews().AddNewtonsoftJson();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite("Data Source=crypto.db"));
builder.Services.AddScoped<IPriceValidator, PriceValidator>();
// Polly resilience policies for CoinGecko API calls
var retryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(r => r.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
    .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
        onRetry: (outcome, delay, attempt, _) =>
        {
            Console.WriteLine($"[Polly] Retry {attempt} after {delay.TotalSeconds}s — {outcome.Result?.StatusCode}");
        });

var circuitBreakerPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .OrResult(r => r.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
    .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30),
        onBreak: (_, duration) => Console.WriteLine($"[Polly] Circuit OPEN for {duration.TotalSeconds}s"),
        onReset: () => Console.WriteLine("[Polly] Circuit CLOSED"));

builder.Services.AddHttpClient<ICryptoPriceService, CryptoPriceService>(client =>
    {
        client.DefaultRequestHeaders.Add("User-Agent", "CryptoPriceTracker/1.0");
        client.DefaultRequestHeaders.Add("Accept", "application/json");
    })
    .AddPolicyHandler(retryPolicy)
    .AddPolicyHandler(circuitBreakerPolicy);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Health checks
builder.Services.AddHttpClient<CoinGeckoHealthCheck>(client =>
{
    client.DefaultRequestHeaders.Add("User-Agent", "CryptoPriceTracker/1.0");
});
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>(name: "database")
    .AddCheck<CoinGeckoHealthCheck>("coingecko-api");

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.MapControllers();
app.MapHealthChecks("/health");
app.Run();