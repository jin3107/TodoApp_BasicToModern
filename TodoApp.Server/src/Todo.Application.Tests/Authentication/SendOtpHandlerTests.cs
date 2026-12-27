using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Todo.Application.Interfaces.Background;
using Todo.Application.Interfaces.Cache;
using Todo.Application.Interfaces.Repositories;
using Todo.Domain.Entities;
using Todo.Domain.Enums;
using Todo.DTOs.Auth.Requests;
using Todo.Infrastructure.Implementations.Authentication;
using Todo.Infrastructure.Implementations.Cache;
using Todo.Models.Entities;

namespace Todo.Application.Tests.Authentication
{
    public class SendOtpHandlerTests
    {
        private const string Email = "a@test.com";
        private const string OtherEmail = "b@test.com";

        private readonly Mock<IOtpCodeRepository> _otpRepository = new();
        private readonly Mock<IEmailService> _emailService = new();
        private readonly ManualTimeProvider _time = new();
        private readonly ServiceProvider _provider;

        public SendOtpHandlerTests()
        {
            var userManager = new Mock<UserManager<ApplicationUser>>(
                Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
            foreach (var email in new[] { Email, OtherEmail })
                userManager.Setup(m => m.FindByEmailAsync(email))
                    .ReturnsAsync(new ApplicationUser { Email = email });

            var services = new ServiceCollection();
            services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
            services.AddDistributedMemoryCache();
            services.AddSingleton<ICacheService, MemoryCacheService>();
            services.AddSingleton<TimeProvider>(_time);
            services.AddSingleton(userManager.Object);
            services.AddSingleton(_otpRepository.Object);
            services.AddSingleton(_emailService.Object);
            services.AddTransient<SendOtpHandler>();
            _provider = services.BuildServiceProvider();
        }

        [Fact]
        public async Task HandleAsync_FourthRequestInWindow_IsRejected()
        {
            for (var i = 0; i < 3; i++)
                Assert.True(await SendAsync(Email));

            Assert.False(await SendAsync("  A@Test.com "));
            Assert.False(await SendAsync(Email, OtpPurpose.VerifyEmail));
            _otpRepository.Verify(r => r.AddAsync(It.IsAny<OtpCode>()), Times.Exactly(3));
            _otpRepository.Verify(r => r.InvalidatePreviousAsync(Email, It.IsAny<OtpPurpose>()), Times.Exactly(3));
        }

        [Fact]
        public async Task HandleAsync_LimitIsPerEmail()
        {
            for (var i = 0; i < 3; i++)
                await SendAsync(Email);

            Assert.True(await SendAsync(OtherEmail));
        }

        [Fact]
        public async Task HandleAsync_AfterTheWindow_IsAcceptedAgain()
        {
            for (var i = 0; i < 4; i++)
                await SendAsync(Email);

            _time.Advance(TimeSpan.FromMinutes(15));

            Assert.True(await SendAsync(Email));
        }

        [Fact]
        public async Task HandleAsync_ParallelRequests_DoNotExceedTheLimit()
        {
            var results = await Task.WhenAll(
                Enumerable.Range(0, 20).Select(_ => Task.Run(() => SendAsync(Email))));

            Assert.Equal(3, results.Count(sent => sent));
        }

        private async Task<bool> SendAsync(string email, OtpPurpose purpose = OtpPurpose.ChangePassword)
        {
            var result = await _provider.GetRequiredService<SendOtpHandler>()
                .HandleAsync(new SendOtpRequest { Email = email, Purpose = purpose });
            return result.IsSuccess;
        }

        private sealed class ManualTimeProvider : TimeProvider
        {
            private DateTimeOffset _now = DateTimeOffset.UtcNow;

            public override DateTimeOffset GetUtcNow() => _now;

            public void Advance(TimeSpan by) => _now += by;
        }
    }
}
