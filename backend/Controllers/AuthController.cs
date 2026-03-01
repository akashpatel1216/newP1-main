using backendAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace backendAPI.Controllers
{
    /// <summary>
    /// US14: Player authentication endpoints.
    /// New players register here; returning players log in to receive a Bearer token.
    /// These endpoints are intentionally public (no [Authorize]).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserService _userService;

        public AuthController(UserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// Register a new player account.
        /// Returns a JWT Bearer token on success so the player is immediately logged in.
        /// </summary>
        [HttpPost("register")]
        public IActionResult Register([FromBody] RegisterRequest request)
        {
            var result = _userService.Register(request);
            if (!result.Success)
                return BadRequest(new { result.Success, result.Message });
            return Ok(result);
        }

        /// <summary>
        /// Login with existing credentials.
        /// Returns a JWT Bearer token on success.
        /// </summary>
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            var result = _userService.Login(request);
            if (!result.Success)
                return Unauthorized(new { result.Success, result.Message });
            return Ok(result);
        }
    }
}
