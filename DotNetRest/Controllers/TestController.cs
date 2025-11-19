using Microsoft.AspNetCore.Mvc;
using DotNetRest.Attributes;
using DotNetRest.Service;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace DotNetRest.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        [HttpGet("public")]
        public IActionResult PublicEndpoint()
        {
            return Ok(new { message = "This is a public endpoint - no authentication required" });
        }

        [HttpGet("protected")]
        [JwtAuthorize]
        public IActionResult ProtectedEndpoint()
        {
            var username = User.Identity?.Name;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            
            return Ok(new { 
                message = "This is a protected endpoint - authentication required",
                username = username,
                role = role
            });
        }

        [HttpGet("admin")]
        [JwtAuthorize("Admin")]
        public IActionResult AdminEndpoint()
        {
            var username = User.Identity?.Name;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            
            return Ok(new { 
                message = "This is an admin-only endpoint",
                username = username,
                role = role
            });
        }

        [HttpGet("user")]
        [JwtAuthorize("User")]
        public IActionResult UserEndpoint()
        {
            var username = User.Identity?.Name;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            
            return Ok(new { 
                message = "This is a user-only endpoint",
                username = username,
                role = role
            });
        }
    }
}
