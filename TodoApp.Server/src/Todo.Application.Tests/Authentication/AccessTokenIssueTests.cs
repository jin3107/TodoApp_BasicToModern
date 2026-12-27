using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Todo.Application.Interfaces.Background;
using Todo.Application.Interfaces.Repositories;
using Todo.Domain.Entities;
using Todo.DTOs.Auth.Requests;
using Todo.Infrastructure.Implementations.Authentication;
using Todo.Models.Entities;

namespace Todo.Application.Tests.Authentication
{
    public class AccessTokenIssueTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManager = new(
            Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
        private readonly IConfiguration _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-signing-key-that-is-long-enough-for-hs256",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience"
            })
            .Build();
        private readonly ApplicationUser _user = new()
        {
            Id = Guid.NewGuid().ToString(), UserName = "a@test.com", Email = "a@test.com", EmailConfirmed = true
        };

        public AccessTokenIssueTests()
        {
            _userManager.Setup(m => m.FindByNameAsync(_user.Email!)).ReturnsAsync(_user);
            _userManager.Setup(m => m.FindByIdAsync(_user.Id)).ReturnsAsync(_user);
            _userManager.Setup(m => m.CheckPasswordAsync(_user, "password")).ReturnsAsync(true);
            _userManager.Setup(m => m.GetRolesAsync(_user)).ReturnsAsync(new List<string> { "User" });
        }

        [Fact]
        public async Task Login_EachAccessTokenHasItsOwnId()
        {
            var roleManager = new Mock<RoleManager<IdentityRole>>(
                Mock.Of<IRoleStore<IdentityRole>>(), null!, null!, null!, null!);
            var handler = new LoginHandler(_userManager.Object, roleManager.Object, _configuration,
                _refreshTokens.Object, NullLogger<LoginHandler>.Instance);
            var request = new LoginRequest { UserName = _user.Email!, Password = "password" };

            var first = await handler.HandleAsync(request, "ip");
            var second = await handler.HandleAsync(request, "ip");

            AssertDistinctIds(first.Data!.AccessToken, second.Data!.AccessToken);
        }

        [Fact]
        public async Task Refresh_EachAccessTokenHasItsOwnId()
        {
            _refreshTokens.Setup(r => r.FindByTokenAsync("refresh")).ReturnsAsync(() => new RefreshTokenModel
            {
                UserId = Guid.Parse(_user.Id),
                RefreshTokenExpiryTime = DateTime.UtcNow.AddMinutes(5)
            });
            var handler = new RefreshTokenHandler(_userManager.Object, _refreshTokens.Object,
                Mock.Of<IEmailService>(), _configuration, NullLogger<RefreshTokenHandler>.Instance);

            var first = await handler.HandleAsync("refresh", "ip");
            var second = await handler.HandleAsync("refresh", "ip");

            AssertDistinctIds(first.Data!.Token, second.Data!.Token);
        }

        private static void AssertDistinctIds(string first, string second)
        {
            var handler = new JwtSecurityTokenHandler();
            var firstId = handler.ReadJwtToken(first).Id;
            var secondId = handler.ReadJwtToken(second).Id;

            Assert.False(string.IsNullOrEmpty(firstId), "The access token has no jti claim.");
            Assert.NotEqual(firstId, secondId);
        }
    }
}
