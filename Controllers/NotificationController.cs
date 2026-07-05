using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.Services;

namespace SubscriptionManager.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/notifications")]
public class NotificationController(
    INotificationService notificationService,
    IUserService userService) : ControllerBase
{
    private long GetUserId()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return long.Parse(userIdStr!);
    }

    [HttpGet("pending")]
    public async Task<ActionResult<List<NotificationResponse>>> GetPendingNotifications()
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            var pending = await notificationService.GetPendingNotificationsAsync(loggedInUserId);
            return Ok(pending);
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

    [HttpPost("{id}/read")]
    public async Task<ActionResult> MarkAsRead(
        [FromRoute] long id)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            await notificationService.MarkAsReadAsync(loggedInUserId, id);
            return Ok(new { message = "Notification marked as read successfully." });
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
