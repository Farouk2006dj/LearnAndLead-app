using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using LearnAndLeadBackend.BLL.DTOs.User;
using Microsoft.AspNetCore.Authorization;
using LearnAndLeadBackend.BLL.DTOs;
using LearnAndLeadBackend.BLL.Services;
using LearnAndLeadBackend.BLL.Extensions;
using LearnAndLeadBackend.BLL.DTOs.Auth;
using System.Security.Claims;

namespace LearnAndLeadBackend.Controllers
{
    [Route("api/Authentication")]
    [ApiController]
    public class AuthController : ControllerBase
    {

        private readonly IAuthService _authService;
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [AllowAnonymous]
        [HttpPost("Login", Name = "Login")]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Login(LoginRequest loginDto)
        {
            var result = await _authService.Login(loginDto);

            return result.ToActionResult(this);
        }


        [AllowAnonymous]
        [HttpPost("RegisterStudent", Name = "RegisterStudent")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> RegisterStudent(RegisterStudentDto studentDto)
        {
            var result = await _authService.RegisterStudent(studentDto);

            if (!result.Success)
            {
                return result.ToActionResult(this);
            }
            return CreatedAtRoute("GetUserById", new { ID = result?.Data?.UserId }, result?.Data);
        }


        [AllowAnonymous]
        [HttpPost("resend-verification")]
        public async Task<IActionResult> ResendVerification(ResendVerificationRequest request)
        {
            await _authService.ResendVerification(request);
            return Ok("If the account needs confirmation, an email was sent.");
        }


        [AllowAnonymous]
        [HttpPost("Refresh", Name = "Refresh")]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Refresh(RefreshRequest request)
        {
            var result = await _authService.Refresh(request);

            return result.ToActionResult(this);
        }

        [AllowAnonymous]
        [HttpPost("Logout")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
        {
            await _authService.Logout(request);
            return NoContent();
        }

        [Authorize]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [HttpPost("LogoutAll")]
        public async Task<IActionResult> LogoutAll()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(claim, out var userId))
                return Unauthorized();

            await _authService.LogoutAll(userId);
            return NoContent();
        }

        [Authorize]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [HttpPost("LogoutOtherDevices")]
        public async Task<IActionResult> LogoutOtherDevices()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
        !Guid.TryParse(User.FindFirstValue("familyId"), out var familyId))
                return Unauthorized();

            await _authService.LogoutOtherDevices(userId, familyId);
            return NoContent();
        }

        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> Me()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(claim, out var userId))
                return Unauthorized();

            var result = await _authService.GetCurrentUser(userId);

            return result.ToActionResult(this);
        }


        [Authorize]
        [HttpPost("ChangePassword")]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
        !Guid.TryParse(User.FindFirstValue("familyId"), out var familyId))
                return Unauthorized();

            var result = await _authService.ChangePassword(userId,familyId,request);

            return result.ToActionResult(this);
        }

        [HttpPost("confirm-email")]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request)
        {
            var result = await _authService.ConfirmEmail(request);
            return result.ToActionResult(this);
        }
    }
}
