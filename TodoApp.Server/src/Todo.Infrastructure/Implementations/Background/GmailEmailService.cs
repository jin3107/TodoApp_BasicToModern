using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using Todo.Application.Interfaces.Background;

namespace Todo.Infrastructure.Implementations.Background
{
    /// <summary>
    /// Sends email through the Gmail API (HTTPS / port 443) as the authorised Gmail account.
    /// Needed on hosts that block outbound SMTP, such as Render's free tier. The message is
    /// sent by Google itself, so SPF/DKIM/DMARC pass for a gmail.com sender.
    /// </summary>
    public class GmailEmailService : IEmailService
    {
        private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
        private const string SendEndpoint = "https://gmail.googleapis.com/gmail/v1/users/me/messages/send";

        // Shared on purpose: avoids socket exhaustion and lets the access token be cached across requests.
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
        private static readonly SemaphoreSlim TokenLock = new(1, 1);
        private static string? _accessToken;
        private static DateTime _accessTokenExpiresUtc = DateTime.MinValue;

        private readonly ILogger<GmailEmailService> _logger;
        private readonly IConfiguration _configuration;

        public GmailEmailService(ILogger<GmailEmailService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string to, string subject, string body, string? htmlBody = null)
        {
            try
            {
                var fromEmail = Require("EmailSettings:FromEmail");
                var fromName = _configuration["EmailSettings:FromName"] ?? "TodoApp";

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(fromName, fromEmail));
                message.To.Add(new MailboxAddress("", to));
                message.Subject = subject;
                message.Body = new BodyBuilder
                {
                    TextBody = body,
                    HtmlBody = htmlBody ?? body.Replace("\n", "<br/>")
                }.ToMessageBody();

                using var stream = new MemoryStream();
                await message.WriteToAsync(stream);
                var raw = Convert.ToBase64String(stream.ToArray())
                    .TrimEnd('=').Replace('+', '-').Replace('/', '_'); // base64url, as the Gmail API requires

                var accessToken = await GetAccessTokenAsync();
                using var request = new HttpRequestMessage(HttpMethod.Post, SendEndpoint)
                {
                    Content = JsonContent.Create(new { raw })
                };
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                using var response = await Http.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    if ((int)response.StatusCode == 401)
                        _accessToken = null; // force a refresh on the next call

                    var detail = await response.Content.ReadAsStringAsync();
                    throw new HttpRequestException($"Gmail API returned {(int)response.StatusCode}: {detail}");
                }

                _logger.LogInformation("Email sent to {To} via Gmail API", to);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To} via Gmail API", to);
                throw;
            }
        }

        private string Require(string key) =>
            _configuration[key] ?? throw new InvalidOperationException($"Missing config: {key}");

        private async Task<string> GetAccessTokenAsync()
        {
            if (_accessToken != null && DateTime.UtcNow < _accessTokenExpiresUtc)
                return _accessToken;

            await TokenLock.WaitAsync();
            try
            {
                if (_accessToken != null && DateTime.UtcNow < _accessTokenExpiresUtc)
                    return _accessToken;

                using var content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = Require("EmailSettings:GmailClientId"),
                    ["client_secret"] = Require("EmailSettings:GmailClientSecret"),
                    ["refresh_token"] = Require("EmailSettings:GmailRefreshToken"),
                    ["grant_type"] = "refresh_token"
                });

                using var response = await Http.PostAsync(TokenEndpoint, content);
                var json = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                    throw new HttpRequestException($"Google token endpoint returned {(int)response.StatusCode}: {json}");

                using var doc = JsonDocument.Parse(json);
                _accessToken = doc.RootElement.GetProperty("access_token").GetString()!;
                var expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32();
                _accessTokenExpiresUtc = DateTime.UtcNow.AddSeconds(expiresIn - 60);
                return _accessToken;
            }
            finally
            {
                TokenLock.Release();
            }
        }
    }
}
