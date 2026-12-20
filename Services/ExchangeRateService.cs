using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace Clutchova.Services
{
    public class ExchangeRateService
    {
        private readonly HttpClient _httpClient;
        private readonly IMemoryCache _cache;

        private const string CacheKey = "USD_ZAR_EXCHANGE_RATE";

        public ExchangeRateService(
            HttpClient httpClient,
            IMemoryCache cache)
        {
            _httpClient = httpClient;
            _cache = cache;
        }

        // ==========================================
        // GET USD TO ZAR EXCHANGE RATE
        // ==========================================

        public async Task<ExchangeRateResult> GetUsdToZarRateAsync()
        {
            if (_cache.TryGetValue(
                CacheKey,
                out ExchangeRateResult? cachedRate) &&
                cachedRate != null)
            {
                return cachedRate;
            }

            using var response = await _httpClient.GetAsync(
                "v2/rate/USD/ZAR");

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            using var document = JsonDocument.Parse(json);

            var root = document.RootElement;

            if (!root.TryGetProperty("rate", out var rateElement) ||
                !root.TryGetProperty("date", out var dateElement))
            {
                throw new InvalidOperationException(
                    "Exchange rate response is incomplete.");
            }

            var rate = rateElement.GetDecimal();

            var dateString = dateElement.GetString();

            if (rate <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid USD/ZAR exchange rate.");
            }

            if (!DateOnly.TryParse(
                dateString,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
            {
                throw new InvalidOperationException(
                    "Invalid exchange rate date.");
            }

            var result = new ExchangeRateResult
            {
                BaseCurrency = "USD",
                TargetCurrency = "ZAR",
                Rate = rate,
                RateDate = date
            };

            // Cache the rate for six hours.
            _cache.Set(
                CacheKey,
                result,
                TimeSpan.FromHours(6));

            return result;
        }

        // ==========================================
        // CONVERT ZAR TO USD
        // ==========================================

        public async Task<decimal> ConvertZarToUsdAsync(
            decimal amountZar)
        {
            if (amountZar <= 0)
            {
                throw new ArgumentException(
                    "Amount must be greater than zero.");
            }

            var exchangeRate =
                await GetUsdToZarRateAsync();

            var amountUsd = Math.Round(
                amountZar / exchangeRate.Rate,
                2,
                MidpointRounding.AwayFromZero);

            if (amountUsd <= 0)
            {
                throw new InvalidOperationException(
                    "Converted USD amount is invalid.");
            }

            return amountUsd;
        }
    }

    // ==========================================
    // EXCHANGE RATE RESULT
    // ==========================================

    public class ExchangeRateResult
    {
        public string BaseCurrency { get; set; } = "USD";

        public string TargetCurrency { get; set; } = "ZAR";

        public decimal Rate { get; set; }

        public DateOnly RateDate { get; set; }
    }
} 