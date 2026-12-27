using MayNghien.Infrastructures.Models.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Todo.Domain.Enums;
using Todo.DTOs.Auth.Requests;
using Todo.DTOs.Auth.Responses;
using Todo.Models.Entities;
using Todo.Application.Interfaces;
using Todo.Application.Interfaces.Authentication;
using Todo.Application.Interfaces.Repositories;

namespace Todo.Infrastructure.Implementations.Authentication
{
    public class ChangePasswordHandler : IChangePasswordHandler
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IOtpCodeRepository _otpRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IUserService _userService;
        private readonly ILogger<ChangePasswordHandler> _logger;

        public ChangePasswordHandler(UserManager<ApplicationUser> userManager,
            IOtpCodeRepository otpRepository, IRefreshTokenRepository refreshTokenRepository,
            IUserService userService, ILogger<ChangePasswordHandler> logger)
        {
            _userManager = userManager;
            _otpRepository = otpRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _userService = userService;
            _logger = logger;
        }

        public async Task<AppResponse<ChangePasswordResponse>> HandleAsync(ChangePasswordRequest request)
        {
            var result = new AppResponse<ChangePasswordResponse>();
            try
            {
                var currentUser = await _userService.GetCurrentUserAsync();
                if (currentUser == null)
                    return result.BuildError("Unauthorized.");

                var email = request.Email.Trim().ToLowerInvariant();
                if (!string.Equals(email, currentUser.Email, StringComparison.OrdinalIgnoreCase))
                    return result.BuildError("You can only change the password of your own account.");

                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                    return result.BuildError("User not found.");

                var verifiedOtp = await _otpRepository.FindRecentlyVerifiedAsync(email, OtpPurpose.ChangePassword);

                if (verifiedOtp == null)
                    return result.BuildError("The OTP has not been verified, or the verification session has expired.");

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var resetResult = await _userManager.ResetPasswordAsync(user, token, request.NewPassword);
                if (!resetResult.Succeeded)
                    return result.BuildError(string.Join(", ", resetResult.Errors.Select(e => e.Description)));

                await _refreshTokenRepository.RevokeByUserIdAsync(Guid.Parse(user.Id));

                verifiedOtp.IsDeleted = true;
                verifiedOtp.ModifiedOn = DateTime.UtcNow;
                await _otpRepository.UpdateAsync(verifiedOtp);

                return result.BuildResult(new ChangePasswordResponse
                {
                    Email = user.Email!
                }, "Password changed successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ChangePassword failed");
                return result.BuildError("An unexpected error occurred. Please try again later.");
            }
        }
    }
}
