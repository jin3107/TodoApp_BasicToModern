using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Todo.Application.Interfaces.Background;

namespace Todo.Infrastructure.Implementations.Background
{
    /// <summary>
    /// Sends email through Mailjet's Send API v3.1 (HTTPS / port 443).
    /// Needed on hosts that block outbound SMTP, such as Render's free tier.
    /// </summary>
    public class MailjetEmailService : IEmailService
    {
        private const string Endpoint = "https://api.mailjet.com/v3.1/send";

        // Shared on purpose: avoids socket exhaustion from per-request HttpClient instances.
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

        private readonly ILogger<MailjetEmailService> _logger;
        private readonly IConfiguration _configuration;

        public MailjetEmailService(ILogger<MailjetEmailService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string to, string subject, string body, string? htmlBody = null)
        {
            try
            {
                var apiKey = _configuration["EmailSettings:MailjetApiKey"]
                    ?? throw new InvalidOperationException("Missing config: EmailSettings:MailjetApiKey");
                var secretKey = _configuration["EmailSettings:MailjetSecretKey"]
                    ?? throw new InvalidOperationException("Missing config: EmailSettings:MailjetSecretKey");
                var fromEmail = _configuration["EmailSettings:FromEmail"]
                    ?? throw new InvalidOperationException("Missing config: EmailSettings:FromEmail");
                var fromName = _configuration["EmailSettings:FromName"] ?? "TodoApp";

                using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
                {
                    Content = JsonContent.Create(new
                    {
                        Messages = new[]
                        {
                            new
                            {
                                From = new { Email = fromEmail, Name = fromName },
                                To = new[] { new { Email = to } },
                                Subject = subject,
                                TextPart = body,
                                HtmlPart = htmlBody ?? body.Replace("\n", "<br/>")
                            }
                        }
                    })
                };
                request.Headers.Authorization = new AuthenticationHeaderValue(
                    "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{apiKey}:{secretKey}")));

                using var response = await Http.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    var detail = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Mailjet returned {(int)response.StatusCode}: {detail}");
                }

                _logger.LogInformation("Email sent to {To} via Mailjet", to);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To} via Mailjet", to);
                throw;
            }
        }
    }
}
