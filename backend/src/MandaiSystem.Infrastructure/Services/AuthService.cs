using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MandaiSystem.Application.Interfaces;
using MandaiSystem.Domain.Entities;
using MandaiSystem.Infrastructure.Data;
using BCrypt.Net;

namespace MandaiSystem.Infrastructure.Services
{
    public class AuthService
    {
        const string AdminMobileNumber = "9588629955";
        const string LegacyAdminMobileNumber = "9999999999";

        readonly AppDbContext _db;
        readonly IJwtTokenService _jwt;
        readonly ISmsSender _sms;
        readonly ILogger<AuthService> _logger;

        public AuthService(AppDbContext db, IJwtTokenService jwt, ISmsSender sms, ILogger<AuthService> logger)
        {
            _db = db; _jwt = jwt; _sms = sms; _logger = logger;
        }

        static string? NormalizeMobileNumber(string mobileNumber)
        {
            var digits = new string((mobileNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length == 12 && digits.StartsWith("91")) digits = digits[2..];
            return digits.Length == 10 ? digits : null;
        }

        async Task<Role?> GetRoleAsync(string roleName, CancellationToken ct)
        {
            return await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == roleName, ct);
        }

        async Task<User?> EnsureOtpUserAsync(string mobileNumber, CancellationToken ct)
        {
            var user = await _db.Users.Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.MobileNumber == mobileNumber, ct);

            // OTP is a login mechanism for provisioned users, not user registration.
            // Keep the existing first-run admin bootstrap, but reject unknown mobiles.
            var expectedRoleName = "SuperAdmin";
            var expectedRole = await GetRoleAsync(expectedRoleName, ct);
            if (expectedRole == null) return null;

            if (user != null)
            {
                if (!user.IsActive) return null;

                if (mobileNumber == AdminMobileNumber && user.RoleId != expectedRole.RoleId)
                {
                    user.RoleId = expectedRole.RoleId;
                    user.Role = expectedRole;
                    if (string.IsNullOrWhiteSpace(user.FullName) || user.FullName == user.MobileNumber)
                        user.FullName = "System Admin";
                    await _db.SaveChangesAsync(ct);
                }
                else if (mobileNumber == LegacyAdminMobileNumber && (user.Role.RoleName == "Admin" || user.Role.RoleName == "SuperAdmin"))
                {
                    var employeeRole = await GetRoleAsync("Employee", ct);
                    if (employeeRole == null) return null;
                    user.RoleId = employeeRole.RoleId;
                    user.Role = employeeRole;
                    await _db.SaveChangesAsync(ct);
                }

                return user;
            }

            // Only the designated bootstrap administrator may be created on first use.
            if (mobileNumber != AdminMobileNumber) return null;

            user = new User
            {
                MobileNumber = mobileNumber,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N")),
                RoleId = expectedRole.RoleId,
                Role = expectedRole,
                FullName = mobileNumber == AdminMobileNumber ? "System Admin" : $"OTP User {mobileNumber}",
                IsActive = true
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);
            return user;
        }

        public async Task<(bool ok, string? accessToken, string? refreshToken, string? error)> LoginPasswordAsync(
            string mobileNumber, string password, string? ip, string? device, CancellationToken ct = default)
        {
            var normalizedMobileNumber = NormalizeMobileNumber(mobileNumber);
            if (normalizedMobileNumber == null)
                return (false, null, null, "Enter a valid 10-digit mobile number.");

            var user = await _db.Users.Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.MobileNumber == normalizedMobileNumber && u.IsActive, ct);

            bool success = user != null && BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);

            _db.LoginHistories.Add(new LoginHistory
            {
                UserId = user?.UserId,
                MobileNumber = normalizedMobileNumber,
                Success = success,
                IPAddress = ip,
                DeviceInfo = device
            });
            await _db.SaveChangesAsync(ct);

            if (!success) return (false, null, null, "Invalid mobile number or password.");

            user!.LastLoginAt = DateTime.UtcNow;
            var marketIds = await _db.EmployeeMarketAssignments
                .Where(a => a.UserId == user.UserId && a.AssignedTo == null && a.Market.IsActive)
                .Select(a => a.MarketId).ToListAsync(ct);
            await _db.SaveChangesAsync(ct);

            var (access, _) = _jwt.CreateAccessToken(user, marketIds);
            var refresh = _jwt.CreateRefreshToken();
            _db.RefreshTokens.Add(new Domain.Entities.RefreshToken
            {
                Token = refresh,
                UserId = user.UserId,
                ExpiresAt = DateTime.UtcNow.AddDays(30)
            });
            await _db.SaveChangesAsync(ct);
            return (true, access, refresh, null);
        }

        public async Task<(bool ok, string? accessToken, string? refreshToken, string? error)> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct = default)
        {
            var token = await _db.RefreshTokens.Include(x => x.User).ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(x => x.Token == refreshToken && !x.IsRevoked, ct);
            if (token == null || token.ExpiresAt <= DateTime.UtcNow || !token.User.IsActive)
            {
                return (false, null, null, "Refresh token invalid or expired.");
            }

            token.IsRevoked = true;
            var user = token.User;
            var marketIds = await _db.EmployeeMarketAssignments
                .Where(a => a.UserId == user.UserId && a.AssignedTo == null && a.Market.IsActive)
                .Select(a => a.MarketId).ToListAsync(ct);

            var (access, _) = _jwt.CreateAccessToken(user, marketIds);
            var newRefresh = _jwt.CreateRefreshToken();
            _db.RefreshTokens.Add(new Domain.Entities.RefreshToken
            {
                Token = newRefresh,
                UserId = user.UserId,
                ExpiresAt = DateTime.UtcNow.AddDays(30)
            });
            await _db.SaveChangesAsync(ct);
            return (true, access, newRefresh, null);
        }

        public async Task<(bool ok, string? error)> RequestOtpAsync(string mobileNumber, CancellationToken ct = default)
        {
            _logger.LogInformation("RequestOtpAsync: Starting OTP request for mobile: {MobileNumber}", mobileNumber);
            
            var normalizedMobileNumber = NormalizeMobileNumber(mobileNumber);
            if (normalizedMobileNumber == null)
            {
                _logger.LogWarning("RequestOtpAsync: Invalid mobile number: {MobileNumber}", mobileNumber);
                return (false, "Enter a valid 10-digit mobile number.");
            }
            _logger.LogInformation("RequestOtpAsync: Normalized mobile: {NormalizedNumber}", normalizedMobileNumber);

            var user = await EnsureOtpUserAsync(normalizedMobileNumber, ct);
            if (user == null)
            {
                _logger.LogWarning("RequestOtpAsync: User not found or inactive for mobile: {NormalizedNumber}", normalizedMobileNumber);
                return (false, "This mobile number is not registered as an active user.");
            }
            _logger.LogInformation("RequestOtpAsync: User found: {UserId} - {FullName}", user.UserId, user.FullName);

            // Local dev only: disable OTP throttle so the test code is always printed immediately.
            var lastOne = await _db.OtpRequests.Where(o => o.MobileNumber == normalizedMobileNumber)
                .OrderByDescending(o => o.OtpId).FirstOrDefaultAsync(ct);
            if (lastOne != null && lastOne.ExpiresAt > DateTime.UtcNow.AddMinutes(1) && false)
                return (false, "Please wait before requesting another OTP.");

            var otp = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            _logger.LogInformation("RequestOtpAsync: Generated OTP for {NormalizedNumber}: {OTP}", normalizedMobileNumber, otp);
            
            _db.OtpRequests.Add(new OtpRequest
            {
                MobileNumber = normalizedMobileNumber,
                OtpHash = BCrypt.Net.BCrypt.HashPassword(otp),
                ExpiresAt = DateTime.UtcNow.AddMinutes(5),
                Attempts = 0
            });
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("RequestOtpAsync: OTP saved to database for {NormalizedNumber}", normalizedMobileNumber);

            _logger.LogInformation("RequestOtpAsync: Sending SMS to {NormalizedNumber}...", normalizedMobileNumber);
            string smsMsg = "Your OTP Number is " + otp + " . Please Enter the OTP to proceed. Thank you, SMC, Solapur. ";
            var (sent, providerResponse) = await _sms.SendAsync(normalizedMobileNumber, smsMsg, ct);
            
            if (!sent)
            {
                _logger.LogError("RequestOtpAsync: SMS send FAILED for {NormalizedNumber}. Response: {ProviderResponse}", normalizedMobileNumber, providerResponse);
                return (false, $"OTP delivery failed: {providerResponse}");
            }
            
            _logger.LogInformation("RequestOtpAsync: SMS sent successfully to {NormalizedNumber}. Provider response: {ProviderResponse}", normalizedMobileNumber, providerResponse);
            return (true, null);
        }

        public async Task<(bool ok, string? accessToken, string? refreshToken, string? error)> VerifyOtpAsync(
            string mobileNumber, string otp, CancellationToken ct = default)
        {
            var normalizedMobileNumber = NormalizeMobileNumber(mobileNumber);
            if (normalizedMobileNumber == null)
                return (false, null, null, "Enter a valid 10-digit mobile number.");

            var record = await _db.OtpRequests
                .Where(o => o.MobileNumber == normalizedMobileNumber && o.ConsumedAt == null && o.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(o => o.OtpId).FirstOrDefaultAsync(ct);

            if (record == null) return (false, null, null, "OTP expired or not requested.");
            if (record.Attempts >= 3) return (false, null, null, "Too many attempts. Request a new OTP.");

            record.Attempts += 1;
            if (!BCrypt.Net.BCrypt.Verify(otp, record.OtpHash))
            {
                await _db.SaveChangesAsync(ct);
                return (false, null, null, "Incorrect OTP.");
            }

            record.ConsumedAt = DateTime.UtcNow;
            var user = await EnsureOtpUserAsync(normalizedMobileNumber, ct);
            if (user == null) return (false, null, null, "This mobile number is not registered as an active user.");
            user.LastLoginAt = DateTime.UtcNow;

            var marketIds = await _db.EmployeeMarketAssignments
                .Where(a => a.UserId == user.UserId && a.AssignedTo == null)
                .Select(a => a.MarketId).ToListAsync(ct);

            _db.LoginHistories.Add(new LoginHistory { UserId = user.UserId, MobileNumber = normalizedMobileNumber, Success = true });
            var (access, _) = _jwt.CreateAccessToken(user, marketIds);
            var refresh = _jwt.CreateRefreshToken();
            _db.RefreshTokens.Add(new Domain.Entities.RefreshToken
            {
                Token = refresh,
                UserId = user.UserId,
                ExpiresAt = DateTime.UtcNow.AddDays(30)
            });
            await _db.SaveChangesAsync(ct);
            return (true, access, refresh, null);
        }
    }
}
