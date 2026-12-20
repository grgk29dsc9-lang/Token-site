using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;

namespace Clutchova.Services
{
    public class PaystackService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        private const string BaseUrl = "https://api.paystack.co";

        public PaystackService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        // ==========================================
        // GET PAYSTACK SECRET KEY
        // ==========================================

        private string GetSecretKey()
        {
            var secretKey =
                _configuration["Paystack:SecretKey"]?.Trim();

            if (string.IsNullOrWhiteSpace(secretKey))
            {
                throw new InvalidOperationException(
                    "Paystack secret key is missing.");
            }

            // Only test mode is permitted.
            if (!secretKey.StartsWith(
                "sk_test_",
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Only Paystack test mode is enabled.");
            }

            return secretKey;
        }

        // ==========================================
        // INITIALIZE PAYMENT
        // ==========================================

        public async Task<string> InitializePaymentAsync(
            string email,
            decimal price,
            string reference,
            string callbackUrl)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException(
                    "A valid email address is required.");
            }

            try
            {
                _ = new MailAddress(email);
            }
            catch (FormatException)
            {
                throw new ArgumentException(
                    "The email address is invalid.");
            }

            if (price <= 0)
            {
                throw new ArgumentException(
                    "Payment amount must be greater than zero.");
            }

            if (string.IsNullOrWhiteSpace(reference))
            {
                throw new ArgumentException(
                    "Payment reference is required.");
            }

            if (!Uri.TryCreate(
                callbackUrl,
                UriKind.Absolute,
                out var callbackUri) ||
                (callbackUri.Scheme != Uri.UriSchemeHttps &&
                 callbackUri.Host != "localhost" &&
                 !callbackUri.IsLoopback))
            {
                throw new ArgumentException(
                    "The Paystack callback URL is invalid.");
            }

            // Convert ZAR to cents safely.
            var amountInCents = decimal.ToInt64(
                Math.Round(
                    price * 100m,
                    0,
                    MidpointRounding.AwayFromZero));

            if (amountInCents <= 0)
            {
                throw new ArgumentException(
                    "The payment amount is invalid.");
            }

            var payload = new
            {
                email = email,
                amount = amountInCents,
                currency = "ZAR",
                reference = reference,
                callback_url = callbackUrl
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{BaseUrl}/transaction/initialize");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    GetSecretKey());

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
                    $"Paystack API error ({(int)response.StatusCode}): {errorBody}");
            }

            var body =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(body);

            var root = json.RootElement;

            if (!root.GetProperty("status").GetBoolean())
            {
                throw new InvalidOperationException(
                    "Paystack initialization failed.");
            }

            var data = root.GetProperty("data");

            var returnedReference =
                data.GetProperty("reference").GetString();

            if (returnedReference != reference)
            {
                throw new InvalidOperationException(
                    "Paystack payment reference mismatch.");
            }

            var checkoutUrl =
                data.GetProperty("authorization_url").GetString();

            if (!Uri.TryCreate(
                checkoutUrl,
                UriKind.Absolute,
                out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                uri.Host != "checkout.paystack.com")
            {
                throw new InvalidOperationException(
                    "Invalid Paystack checkout URL.");
            }

            return checkoutUrl!;
        }

        // ==========================================
        // VERIFY PAYMENT
        // ==========================================

        public async Task<bool> VerifyPaymentAsync(
            string reference,
            decimal expectedPrice)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                throw new ArgumentException(
                    "Payment reference is required.");
            }

            if (expectedPrice <= 0)
            {
                throw new ArgumentException(
                    "Expected payment amount must be greater than zero.");
            }

            var expectedAmountInCents = decimal.ToInt64(
                Math.Round(
                    expectedPrice * 100m,
                    0,
                    MidpointRounding.AwayFromZero));

            var safeReference =
                Uri.EscapeDataString(reference);

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"{BaseUrl}/transaction/verify/{safeReference}");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    GetSecretKey());

            using var response =
                await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                response.EnsureSuccessStatusCode();
            }

            var body =
                await response.Content.ReadAsStringAsync();

            using var json = JsonDocument.Parse(body);

            var root = json.RootElement;

            if (!root.GetProperty("status").GetBoolean())
            {
                return false;
            }

            var data = root.GetProperty("data");

            var transactionStatus =
                data.GetProperty("status").GetString();

            var returnedReference =
                data.GetProperty("reference").GetString();

            var currency =
                data.GetProperty("currency").GetString();

            var domain =
                data.GetProperty("domain").GetString();

            var amount =
                data.GetProperty("amount").GetInt64();

            // All conditions must match before payment
            // can be considered successfully verified.
            return
                transactionStatus == "success" &&
                returnedReference == reference &&
                currency == "ZAR" &&
                domain == "test" &&
                amount == expectedAmountInCents;
        }
    }
} 