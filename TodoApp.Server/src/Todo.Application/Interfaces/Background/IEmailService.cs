namespace Todo.Application.Interfaces.Background
{
    public interface IEmailService
    {
        /// <param name="body">Plain-text body (also the text alternative).</param>
        /// <param name="htmlBody">Optional HTML body; when null, <paramref name="body"/> is converted with line breaks.</param>
        Task SendEmailAsync(string to, string subject, string body, string? htmlBody = null);
    }
}
