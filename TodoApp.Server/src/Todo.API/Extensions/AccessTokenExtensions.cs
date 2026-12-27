namespace Todo.API.Extensions
{
    public static class AccessTokenExtensions
    {
        private const string BearerPrefix = "Bearer ";

        // The Authorization header wins over the AuthToken cookie.
        public static string? GetAccessToken(this HttpRequest request)
        {
            var header = request.Headers.Authorization.FirstOrDefault();
            if (header != null && header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var token = header.Substring(BearerPrefix.Length).Trim();
                if (token.Length > 0)
                    return token;
            }

            return request.Cookies["AuthToken"];
        }
    }
}
