using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clutchova.Services
{
    public class PayPalService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ExchangeRateService _exchangeRateService;

        // Retained for compatibility with the existing PayPalController.
        public const decimal SandboxZarPerUsd = 20m;

        public PayPalService(
            HttpClient httpClient,
            IConfiguration configuration,
            ExchangeRateService exchangeRateService)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _exchangeRateService = exchangeRateService;
        }

        // ==========================================
        // GET PAYPAL ACCESS TOKEN
        // ==========================================

        public async Task<string> GetAccessTokenAsync()
        {
            var clientId = _configuration["PayPal:ClientId"];
            var clientSecret = _configuration["PayPal:ClientSecret"];
            var baseUrl = _configuration["PayPal:BaseUrl"];

            if (string.IsNullOrWhiteSpace(clientId) ||
                string.IsNullOrWhiteSpace(clientSecret))
            {
                throw new InvalidOperationException(
                    "PayPal credentials are missing.");
            }

            // Only Sandbox is permitted.
            if (baseUrl != "https://api-m.sandbox.paypal.com")
            {
                throw new InvalidOperationException(
                    "Only PayPal Sandbox is enabled.");
            }

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(
                    $"{clientId}:{clientSecret}"));

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{baseUrl}/v1/oauth2/token");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Basic",
                    credentials);

            request.Content = new StringContent(
                "grant_type=client_credentials",
                Encoding.UTF8,
                "application/x-www-form-urlencoded");

            using var response =
                await _httpClient.SendAsync(request);

            response.EnsureSuccessStatusCode();

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            return json.RootElement
                .GetProperty("access_token")
                .GetString()
                ?? throw new InvalidOperationException(
                    "PayPal access token was not received.");
        }

        // ==========================================
        // CREATE PAYPAL ORDER - MEMBERSHIP
        // ==========================================

        public async Task<(
            string OrderId,
            string ApprovalUrl,
            decimal PriceUsd,
            decimal ExchangeRate,
            DateOnly ExchangeRateDate)>
            CreateOrderAsync(
                string plan,
                decimal priceZar,
                string returnUrl,
                string cancelUrl)
        {
            if (priceZar <= 0)
            {
                throw new ArgumentException(
                    "Payment amount must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(plan))
            {
                throw new ArgumentException(
                    "Membership plan is required.");
            }

            ValidateReturnUrls(returnUrl, cancelUrl);

            var exchangeRate =
                await _exchangeRateService.GetUsdToZarRateAsync();

            if (exchangeRate.Rate <= 0)
            {
                throw new InvalidOperationException(
                    "The exchange rate is invalid.");
            }

            var priceUsd = Math.Round(
                priceZar / exchangeRate.Rate,
                2,
                MidpointRounding.AwayFromZero);

            if (priceUsd <= 0)
            {
                throw new InvalidOperationException(
                    "The converted payment amount is invalid.");
            }

            var token = await GetAccessTokenAsync();

            var baseUrl = _configuration["PayPal:BaseUrl"];

            var payload = new
            {
                intent = "CAPTURE",

                purchase_units = new[]
                {
                    new
                    {
                        description =
                            $"Clutchova {plan} - 30 Day Membership",

                        amount = new
                        {
                            currency_code = "USD",

                            value = priceUsd.ToString(
                                "0.00",
                                CultureInfo.InvariantCulture)
                        }
                    }
                },

                payment_source = new
                {
                    paypal = new
                    {
                        experience_context = new
                        {
                            brand_name = "Clutchova",
                            shipping_preference = "NO_SHIPPING",
                            user_action = "PAY_NOW",
                            return_url = returnUrl,
                            cancel_url = cancelUrl
                        }
                    }
                }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{baseUrl}/v2/checkout/orders");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response =
                await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody =
                    await response.Content.ReadAsStringAsync();

                throw new InvalidOperationException(
                    $"PayPal API error ({(int)response.StatusCode}): {errorBody}");
            }

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var orderId = json.RootElement
                .GetProperty("id")
                .GetString();

            var approvalUrl =
                GetApprovalUrl(json.RootElement);

            return (
                orderId!,
                approvalUrl,
                priceUsd,
                exchangeRate.Rate,
                exchangeRate.RateDate);
        }

        // ==========================================
        // CREATE PAYPAL ORDER - COACHING BOOKING
        // ==========================================

        public async Task<(
            string OrderId,
            string ApprovalUrl,
            decimal PriceUsd,
            decimal ExchangeRate,
            DateOnly ExchangeRateDate)>
            CreateBookingOrderAsync(
                int bookingId,
                decimal priceZar,
                string returnUrl,
                string cancelUrl)
        {
            if (bookingId <= 0)
            {
                throw new ArgumentException(
                    "A valid booking ID is required.");
            }

            if (priceZar <= 0)
            {
                throw new ArgumentException(
                    "Booking amount must be greater than zero.");
            }

            ValidateReturnUrls(returnUrl, cancelUrl);

            var exchangeRate =
                await _exchangeRateService.GetUsdToZarRateAsync();

            if (exchangeRate.Rate <= 0)
            {
                throw new InvalidOperationException(
                    "The exchange rate is invalid.");
            }

            var priceUsd = Math.Round(
                priceZar / exchangeRate.Rate,
                2,
                MidpointRounding.AwayFromZero);

            if (priceUsd <= 0)
            {
                throw new InvalidOperationException(
                    "The converted booking amount is invalid.");
            }

            var token = await GetAccessTokenAsync();

            var baseUrl = _configuration["PayPal:BaseUrl"];

            var payload = new
            {
                intent = "CAPTURE",

                purchase_units = new[]
                {
                    new
                    {
                        reference_id = $"BOOKING-{bookingId}",

                        custom_id = bookingId.ToString(),

                        description =
                            $"Clutchova Coaching Booking #{bookingId}",

                        amount = new
                        {
                            currency_code = "USD",

                            value = priceUsd.ToString(
                                "0.00",
                                CultureInfo.InvariantCulture)
                        }
                    }
                },

                payment_source = new
                {
                    paypal = new
                    {
                        experience_context = new
                        {
                            brand_name = "Clutchova",
                            shipping_preference = "NO_SHIPPING",
                            user_action = "PAY_NOW",
                            return_url = returnUrl,
                            cancel_url = cancelUrl
                        }
                    }
                }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{baseUrl}/v2/checkout/orders");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            request.Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            using var response =
                await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody =
                    await response.Content.ReadAsStringAsync();

                throw new InvalidOperationException(
                    $"PayPal API error ({(int)response.StatusCode}): {errorBody}");
            }

            var responseBody =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(responseBody);

            var orderId = json.RootElement
                .GetProperty("id")
                .GetString();

            var approvalUrl =
                GetApprovalUrl(json.RootElement);

            return (
                orderId!,
                approvalUrl,
                priceUsd,
                exchangeRate.Rate,
                exchangeRate.RateDate);
        }

        // ==========================================
        // GET AND VALIDATE PAYPAL APPROVAL URL
        // ==========================================

        private static string GetApprovalUrl(JsonElement root)
        {
            if (!root.TryGetProperty("id", out var id) ||
                string.IsNullOrWhiteSpace(id.GetString()))
            {
                throw new InvalidOperationException(
                    "PayPal order ID was not received.");
            }

            if (!root.TryGetProperty("links", out var links))
            {
                throw new InvalidOperationException(
                    "PayPal approval links were not received.");
            }

            foreach (var link in links.EnumerateArray())
            {
                if (!link.TryGetProperty("rel", out var relElement))
                    continue;

                var rel = relElement.GetString();

                if (rel != "approve" && rel != "payer-action")
                    continue;

                if (!link.TryGetProperty("href", out var hrefElement))
                    continue;

                var approvalUrl = hrefElement.GetString();

                if (string.IsNullOrWhiteSpace(approvalUrl))
                    continue;

                if (Uri.TryCreate(
                    approvalUrl,
                    UriKind.Absolute,
                    out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps &&
                    uri.Host == "www.sandbox.paypal.com")
                {
                    return approvalUrl;
                }
            }

            throw new InvalidOperationException(
                "A valid PayPal Sandbox approval link was not received.");
        }

        // ==========================================
        // VALIDATE RETURN AND CANCEL URLS
        // ==========================================

        private static void ValidateReturnUrls(
            string returnUrl,
            string cancelUrl)
        {
            if (!Uri.TryCreate(
                returnUrl,
                UriKind.Absolute,
                out var returnUri) ||
                (returnUri.Scheme != Uri.UriSchemeHttps &&
                 returnUri.Host != "localhost"))
            {
                throw new ArgumentException(
                    "The PayPal return URL is invalid.");
            }

            if (!Uri.TryCreate(
                cancelUrl,
                UriKind.Absolute,
                out var cancelUri) ||
                (cancelUri.Scheme != Uri.UriSchemeHttps &&
                 cancelUri.Host != "localhost"))
            {
                throw new ArgumentException(
                    "The PayPal cancel URL is invalid.");
            }
        }

        // ==========================================
        // CAPTURE PAYPAL PAYMENT
        // ==========================================

        public async Task<string> CaptureOrderAsync(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId))
            {
                throw new ArgumentException(
                    "A valid PayPal order ID is required.");
            }

            var token = await GetAccessTokenAsync();

            var baseUrl = _configuration["PayPal:BaseUrl"];

            var safeOrderId = Uri.EscapeDataString(orderId);

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{baseUrl}/v2/checkout/orders/{safeOrderId}/capture");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            request.Headers.Add(
                "PayPal-Request-Id",
                $"capture-{orderId}");

            request.Headers.Add(
                "Prefer",
                "return=representation");

            request.Content = new StringContent(
                "{}",
                Encoding.UTF8,
                "application/json");

            using var response =
                await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                // If capture response fails, retrieve the order.
                // This helps handle cases where PayPal processed
                // the capture but the original response was lost.

                using var checkRequest = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{baseUrl}/v2/checkout/orders/{safeOrderId}");

                checkRequest.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        token);

                using var checkResponse =
                    await _httpClient.SendAsync(checkRequest);

                checkResponse.EnsureSuccessStatusCode();

                return await checkResponse.Content.ReadAsStringAsync();
            }

            return await response.Content.ReadAsStringAsync();
        }
    }
} 