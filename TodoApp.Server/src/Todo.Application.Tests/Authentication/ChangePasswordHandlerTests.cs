using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Todo.Application.Interfaces;
using Todo.Application.Interfaces.Repositories;
using Todo.Domain.Entities;
using Todo.Domain.Enums;
using Todo.DTOs.Auth;
using Todo.DTOs.Auth.Requests;
using Todo.Infrastructure.Implementations.Authentication;
using Todo.Models.Entities;

namespace Todo.Application.Tests.Authentication
{
    public class ChangePasswordHandlerTests
    {
        private const string OwnEmail = "a@test.com";
        private const string OtherEmail = "b@test.com";
        private const string NewPassword = "N3w-password!";

        private readonly Mock<UserManager<ApplicationUser>> _userManager = new(
            Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        private readonly Mock<IOtpCodeRepository> _otpRepository = new();
        private readonly Mock<IRefreshTokenRepository> _refreshTokenRepository = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly ServiceProvider _provider;

        public ChangePasswordHandlerTests()
        {
            foreach (var email in new[] { OwnEmail, OtherEmail })
            {
                var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), Email = email };
                _userManager.Setup(m => m.FindByEmailAsync(email)).ReturnsAsync(user);
                _otpRepository.Setup(r => r.FindRecentlyVerifiedAsync(email, OtpPurpose.ChangePassword))
                    .ReturnsAsync(new OtpCode { Email = email });
            }

            _userManager.Setup(m => m.GeneratePasswordResetTokenAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync("reset-token");
            _userManager.Setup(m => m.ResetPasswordAsync(It.IsAny<ApplicationUser>(), "reset-token", NewPassword))
                .ReturnsAsync(IdentityResult.Success);

            var services = new ServiceCollection();
            services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
            services.AddSingleton(_userManager.Object);
            services.AddSingleton(_otpRepository.Object);
            services.AddSingleton(_refreshTokenRepository.Object);
            services.AddSingleton(_userService.Object);
            services.AddSingleton<ChangePasswordHandler>();
            _provider = services.BuildServiceProvider();
        }

        [Theory]
        [InlineData(OwnEmail)]
        [InlineData("  A@Test.com ")]
        public async Task HandleAsync_OwnEmail_ChangesPassword(string requestEmail)
        {
            SignInAs(OwnEmail);

            var result = await ChangePasswordAsync(requestEmail);

            Assert.True(result.IsSuccess);
            VerifyPasswordResets(Times.Once());
        }

        [Fact]
        public async Task HandleAsync_AnotherUsersEmail_IsRejected()
        {
            SignInAs(OwnEmail);

            var result = await ChangePasswordAsync(OtherEmail);

            Assert.False(result.IsSuccess);
            VerifyPasswordResets(Times.Never());
        }

        [Fact]
        public async Task HandleAsync_NoSignedInUser_IsRejected()
        {
            var result = await ChangePasswordAsync(OwnEmail);

            Assert.False(result.IsSuccess);
            VerifyPasswordResets(Times.Never());
        }

        private void SignInAs(string email)
            => _userService.Setup(s => s.GetCurrentUserAsync())
                .ReturnsAsync(new CurrentUserDto { Id = "current", Email = email, Roles = new List<string> { "User" } });

        private Task<MayNghien.Infrastructures.Models.Responses.AppResponse<DTOs.Auth.Responses.ChangePasswordResponse>> ChangePasswordAsync(string email)
            => _provider.GetRequiredService<ChangePasswordHandler>().HandleAsync(new ChangePasswordRequest
            {
                Email = email,
                NewPassword = NewPassword,
                ConfirmNewPassword = NewPassword
            });

        private void VerifyPasswordResets(Times times)
            => _userManager.Verify(m => m.ResetPasswordAsync(
                It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), times);
    }
}
