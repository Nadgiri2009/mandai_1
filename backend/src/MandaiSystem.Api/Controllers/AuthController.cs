using Microsoft.AspNetCore.Mvc;
using MandaiSystem.Api.DTOs;
using MandaiSystem.Infrastructure.Services;

namespace MandaiSystem.Api.Controllers
{
    [ApiController]
    [Route("api/v1/auth")]
    public class AuthController : ControllerBase
    {
        readonly AuthService _auth;
        public AuthController(AuthService auth) => _auth = auth;

        [HttpPost("login/password")]
        public IActionResult LoginPassword(LoginPasswordRequest req, CancellationToken ct)
        {
            return Forbid("Password login is disabled. Use OTP login instead.");
        }

        [HttpPost("otp/request")]
        public async Task<IActionResult> RequestOtp(OtpRequestDto req, CancellationToken ct)
        {
            var (ok, error) = await _auth.RequestOtpAsync(req.MobileNumber, ct);
            if (!ok) return BadRequest(new { error = new { code = "OTP_REQUEST_FAILED", message = error } });
            return Ok(new { message = "OTP sent", expiresInSec = 300 });
        }

        [HttpPost("otp/verify")]
        public async Task<IActionResult> VerifyOtp(OtpVerifyDto req, CancellationToken ct)
        {
            var (ok, access, refresh, error) = await _auth.VerifyOtpAsync(req.MobileNumber, req.Otp, ct);
            if (!ok) return Unauthorized(new { error = new { code = "OTP_VERIFY_FAILED", message = error } });
            return Ok(new { accessToken = access, refreshToken = refresh });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(RefreshRequest req, CancellationToken ct)
        {
            var (ok, access, refresh, error) = await _auth.RefreshAccessTokenAsync(req.RefreshToken, ct);
            if (!ok) return Unauthorized(new { error = new { code = "REFRESH_FAILED", message = error } });
            return Ok(new { accessToken = access, refreshToken = refresh });
        }
    }
}
