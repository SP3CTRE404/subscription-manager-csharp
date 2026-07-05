using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.Services;

namespace SubscriptionManager.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly Security.JwtService _jwtService;

    public AuthController(IUserService userService, Security.JwtService jwtService)
    {
        _userService = userService;
        _jwtService = jwtService;
    }

    [EnableRateLimiting("AuthLimiter")]
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register([FromBody] RegisterRequest request)
    {
        try
        {
            var user = await _userService.RegisterUserAsync(
                request.Email,
                request.Password,
                request.FullName,
                request.DateOfBirth,
                request.CreateHousehold,
                request.HouseholdName ?? string.Empty, 
                request.CurrencySymbol ?? string.Empty,
                request.Country ?? string.Empty
            );

            return StatusCode(201, UserResponse.FromUser(user));
        }
        catch (InvalidOperationException e)
        {
            return Conflict(new { message = e.Message });
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
    }

    [EnableRateLimiting("AuthLimiter")]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await _userService.FindByEmailAsync(request.Email);
        
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        string generatedToken = _jwtService.GenerateToken(user); 

        var loginResponse = new LoginResponse 
        {
            Token = generatedToken,
            User = UserResponse.FromUser(user)
        };

        return Ok(loginResponse);
    }
}