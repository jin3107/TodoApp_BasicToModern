using MayNghien.Infrastructures.Models.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using Todo.Domain.Entities;
using Todo.Domain.Enums;
using Todo.DTOs.Auth.Requests;
using Todo.DTOs.Auth.Responses;
using Todo.Models.Entities;
using Todo.Application.Interfaces.Authentication;
using Todo.Application.Interfaces.Background;
using Todo.Application.Interfaces.Cache;
using Todo.Application.Interfaces.Repositories;

namespace Todo.Infrastructure.Implementations.Authentication
{
    public class SendOtpHandler : ISendOtpHandler
    {
        private const int MaxSendsPerWindow = 3;
        private static readonly TimeSpan SendWindow = TimeSpan.FromMinutes(15);

        // Makes the read-then-write on the send history atomic within this instance.
        private static readonly SemaphoreSlim SendGate = new(1, 1);

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IOtpCodeRepository _otpRepository;
        private readonly IEmailService _emailService;
        private readonly ICacheService _cache;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<SendOtpHandler> _logger;

        public SendOtpHandler(UserManager<ApplicationUser> userManager,
            IOtpCodeRepository otpRepository, IEmailService emailService,
            ICacheService cache, TimeProvider timeProvider,
            ILogger<SendOtpHandler> logger)
        {
            _userManager = userManager;
            _otpRepository = otpRepository;
            _emailService = emailService;
            _cache = cache;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<AppResponse<SendOtpResponse>> HandleAsync(SendOtpRequest request)
        {
            var result = new AppResponse<SendOtpResponse>();
            try
            {
                var email = request.Email.Trim().ToLowerInvariant();
                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                    return result.BuildError("Email address does not exist.");

                if (!await TryRecordSendAsync(email))
                    return result.BuildError("Too many OTP requests. Please try again later.");

                await _otpRepository.InvalidatePreviousAsync(email, request.Purpose);

                var otp = GenerateOtp();
                await _otpRepository.AddAsync(new OtpCode
                {
                    Email = email,
                    Code = otp,
                    Purpose = request.Purpose,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                    IsUsed = false,
                    AttemptCount = 0,
                    CreatedOn = DateTime.UtcNow
                });

                var subject = request.Purpose == OtpPurpose.ChangePassword
                    ? "Confirm your TodoApp password change."
                    : "Verify your TodoApp account";

                await _emailService.SendEmailAsync(email, subject,
                    $"Your OTP code is: {otp}\nThe code is valid for 5 minutes.");

                return result.BuildResult(new SendOtpResponse
                {
                    Email = email,
                    Message = "The OTP has been sent to your email."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SendOtp failed");
                return result.BuildError("An unexpected error occurred. Please try again later.");
            }
        }

        private async Task<bool> TryRecordSendAsync(string email)
        {
            var key = $"otp-send:{email}";
            await SendGate.WaitAsync();
            try
            {
                var now = _timeProvider.GetUtcNow();
                var sends = await _cache.GetAsync<List<DateTimeOffset>>(key) ?? new List<DateTimeOffset>();
                sends.RemoveAll(sentAt => sentAt <= now - SendWindow);
                if (sends.Count >= MaxSendsPerWindow)
                    return false;

                sends.Add(now);
                await _cache.SetAsync(key, sends, SendWindow);
                return true;
            }
            finally
            {
                SendGate.Release();
            }
        }

        private static string GenerateOtp()
        {
            using var rng = RandomNumberGenerator.Create();
            var bytes = new byte[4];
            rng.GetBytes(bytes);
            return (Math.Abs(BitConverter.ToInt32(bytes, 0)) % 1000000).ToString("D6");
        }
    }
}
