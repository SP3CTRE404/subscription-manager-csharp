using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.Services;

namespace SubscriptionManager.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
public class UserController(IUserService userService) : ControllerBase
{
    private long GetUserId()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return long.Parse(userIdStr!);
    }

    [HttpGet("profile")]
    public async Task<ActionResult<UserResponse>> GetProfile()
    {
        long loggedInUserId = GetUserId();
        var user = await userService.FindByIdAsync(loggedInUserId);

        if (user == null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(UserResponse.FromUser(user));
    }

    [HttpPut("profile")]
    public async Task<ActionResult<UserResponse>> UpdateProfile(
        [FromBody] ProfileUpdateRequest request)
    {
        long loggedInUserId = GetUserId();
        var user = await userService.FindByIdAsync(loggedInUserId);

        if (user == null)
        {
            return NotFound(new { message = "User not found." });
        }

        var updatedUser = await userService.UpdateProfileAsync(user, request);
        return Ok(UserResponse.FromUser(updatedUser));
    }

    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "User not found." });

            await userService.ChangePasswordAsync(user, request.CurrentPassword ?? "", request.NewPassword ?? "");
            return Ok(new { message = "Password changed successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("reset-password")]
    public async Task<IActionResult> ResetPassword(
    [FromBody] PasswordResetRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "User not found." });

            await userService.ResetPasswordAsync(user, request.NewPassword ?? "");
            return Ok(new { message = "Password has been reset successfully." });
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
    }

    [HttpDelete("profile")]
    public async Task<IActionResult> DeleteProfile()
    {
        long loggedInUserId = GetUserId();
        try
        {
            await userService.DeleteUserAsync(loggedInUserId);
            return Ok(new { message = "Account deleted successfully." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}