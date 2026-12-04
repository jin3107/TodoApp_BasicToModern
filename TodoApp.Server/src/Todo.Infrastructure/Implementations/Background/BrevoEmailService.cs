using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Todo.Application.Interfaces.Background;

namespace Todo.Infrastructure.Implementations.Background
{
    /// <summary>
    /// Sends email through Brevo's transactional HTTP API (HTTPS / port 443).
    /// Needed on hosts that block outbound SMTP, such as Render's free tier.
    /// </summary>
    public class BrevoEmailService : IEmailService
    {
        private const string Endpoint = "https://api.brevo.com/v3/smtp/email";

        // Shared on purpose: avoids socket exhaustion from per-request HttpClient instances.
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

        private readonly ILogger<BrevoEmailService> _logger;
        private readonly IConfiguration _configuration;

        public BrevoEmailService(ILogger<BrevoEmailService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string to, string subject, string body, string? htmlBody = null)
        {
            try
            {
                var apiKey = _configuration["EmailSettings:BrevoApiKey"]
                    ?? throw new InvalidOperationException("Missing config: EmailSettings:BrevoApiKey");
                var fromEmail = _configuration["EmailSettings:FromEmail"]
                    ?? throw new InvalidOperationException("Missing config: EmailSettings:FromEmail");
                var fromName = _configuration["EmailSettings:FromName"] ?? "TodoApp";

                using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
                {
                    Content = JsonContent.Create(new
                    {
                        sender = new { name = fromName, email = fromEmail },
                        to = new[] { new { email = to } },
                        subject,
                        textContent = body,
                        htmlContent = htmlBody ?? body.Replace("\n", "<br/>")
                    })
                };
                request.Headers.Add("api-key", apiKey);

                using var response = await Http.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    var detail = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Brevo returned {(int)response.StatusCode}: {detail}");
                }

                _logger.LogInformation("Email sent to {To} via Brevo", to);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To} via Brevo", to);
                throw;
            }
        }
    }
}
