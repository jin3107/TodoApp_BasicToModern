using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Todo.API.Controllers;
using Todo.API.Extensions;
using Todo.Application.Interfaces.Authentication;
using Todo.Application.Interfaces.Repositories;

namespace Todo.Application.Tests.Authentication
{
    public class LogoutTokenTests
    {
        private const string Key = "test-signing-key-that-is-long-enough-for-hs256";
        private const string Issuer = "test-issuer";
        private const string Audience = "test-audience";

        private readonly Mock<IBlacklistedTokenRepository> _blacklist = new();

        [Theory]
        [InlineData("Authorization", "Bearer ")]
        [InlineData("Cookie", "AuthToken=")]
        public async Task Request_TokenNotBlacklisted_IsAccepted(string header, string prefix)
        {
            var status = await CallProtectedEndpointAsync(header, prefix + CreateToken());

            Assert.Equal(HttpStatusCode.OK, status);
        }

        [Theory]
        [InlineData("Authorization", "Bearer ")]
        [InlineData("Cookie", "AuthToken=")]
        public async Task Request_BlacklistedToken_IsRejected(string header, string prefix)
        {
            var token = CreateToken();
            _blacklist.Setup(r => r.IsBlacklistedAsync(token)).ReturnsAsync(true);

            var status = await CallProtectedEndpointAsync(header, prefix + token);

            Assert.Equal(HttpStatusCode.Unauthorized, status);
        }

        [Theory]
        [InlineData("Authorization", "Bearer header-token", "header-token")]
        [InlineData("Cookie", "AuthToken=cookie-token", "cookie-token")]
        public async Task Logout_PassesTheCallersAccessTokenToTheHandler(string header, string value, string expected)
        {
            var logout = new Mock<ILogoutHandler>();
            var controller = new AuthenticationsController(null!, null!, null!, logout.Object,
                null!, null!, null!, Mock.Of<Microsoft.Extensions.Hosting.IHostEnvironment>(), null!)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
            controller.Request.Headers[header] = value;

            await controller.Logout();

            logout.Verify(h => h.HandleAsync(It.IsAny<string>(), expected), Times.Once);
        }

        private async Task<HttpStatusCode> CallProtectedEndpointAsync(string header, string value)
        {
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = Key,
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience
            });
            builder.Services.AddJwtAuthentication(builder.Configuration);
            builder.Services.AddAuthorization();
            builder.Services.AddSingleton(_blacklist.Object);

            await using var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapGet("/protected", () => Results.Ok()).RequireAuthorization();
            await app.StartAsync();

            using var request = new HttpRequestMessage(HttpMethod.Get, "/protected");
            request.Headers.Add(header, value);
            using var response = await app.GetTestClient().SendAsync(request);
            return response.StatusCode;
        }

        private static string CreateToken()
        {
            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(Issuer, Audience,
                new[] { new Claim(ClaimTypes.Name, "a@test.com") },
                expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: credentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
