using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Common;
using TaskFlow.BLL.DTOs.Auth;
using TaskFlow.BLL.Interfaces;

namespace TaskFlow.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<ApiResponse<bool>>> Register([FromBody] RegisterRequest request)
        {
            var result = await _authService.RegisterAsync(request);

            if (!result.Succeeded)
            {
                var errors = result.Errors
                    .GroupBy(e => e.Code)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.Description).ToArray());

                return BadRequest(ApiResponse<bool>.Fail("Registration failed.", errors));
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<bool>.Ok(true, "User registered successfully."));
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<bool>>> Login([FromBody] LoginRequest request)
        {
            var succeeded = await _authService.LoginAsync(request);

            if (!succeeded)
            {
                return Unauthorized(ApiResponse<bool>.Fail("Invalid email or password."));
            }

            return Ok(ApiResponse<bool>.Ok(true, "Login successful."));
        }
    }
}
