using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.Services;

namespace SubscriptionManager.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/subscriptions")]
public class SubscriptionController(ISubscriptionService subscriptionService) : ControllerBase
{
    private long GetUserId()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return long.Parse(userIdStr!);
    }

    [HttpPost("add")]
    public async Task<ActionResult<SubscriptionResponse>> AddSubscription(
        [FromBody] SubscriptionRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.CreateSubscriptionAsync(request, loggedInUserId);

            return CreatedAtAction(nameof(GetAllSubscriptions), new { userId = response.OwnerId }, response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("user/{userId}")]
    public async Task<ActionResult<List<SubscriptionResponse>>> GetAllSubscriptions(
            long userId)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.GetAllSubscriptionsForUserAsync(userId, loggedInUserId);
            return Ok(response);
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
    }

    [HttpGet("user/{userId}/monthly-total")]
    public async Task<ActionResult<decimal>> GetMonthlyTotal(
        long userId)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.CalculateTotalMonthlyCostForUserAsync(userId, loggedInUserId);
            return Ok(response);
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
    }

    [HttpGet("user/{userId}/due")]
    public async Task<ActionResult<List<SubscriptionResponse>>> GetDueSubscriptions(
            long userId)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.GetDueSubscriptionsForUserAsync(userId, loggedInUserId);
            return Ok(response);
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
    }

    [HttpGet("user/{userId}/expired")]
    public async Task<ActionResult<List<SubscriptionResponse>>> GetExpiredSubscriptions(
            [FromRoute] long userId)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.GetExpiredSubscriptionsForUserAsync(userId, loggedInUserId);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("{id}/history")]
    public async Task<ActionResult<List<SubscriptionHistoryResponse>>> GetSubscriptionHistory(
            [FromRoute] long id)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.GetSubscriptionHistoryAsync(id, loggedInUserId);
            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }
    
    [HttpGet("user/{userId}/history")]
    public async Task<IActionResult> GetUserHistory(
        [FromRoute] long userId,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var allHistory = await subscriptionService.GetUserHistoryAsync(userId, loggedInUserId);

            int fromIndex = page * size;

            if (fromIndex >= allHistory.Count || fromIndex < 0)
            {
                return Ok(new
                {
                    content = new List<object>(),
                    page,
                    size,
                    totalElements = allHistory.Count,
                    hasMore = false
                });
            }
            int countToTake = Math.Min(size, allHistory.Count - fromIndex);
            var pageContent = allHistory.GetRange(fromIndex, countToTake);
            return Ok(new
            {
                content = pageContent,
                page,
                size,
                totalElements = allHistory.Count,
                hasMore = (fromIndex + countToTake) < allHistory.Count
            });
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<SubscriptionResponse>> UpdateSubscription(
        [FromRoute]long id,
        [FromBody] SubscriptionRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.UpdateSubscriptionAsync(id, request, loggedInUserId);
            return Ok(response);
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}/expire")]
    public async Task<ActionResult<SubscriptionResponse>> ExpireSubscription(
        [FromRoute] long id)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.ExpireSubscriptionAsync(id, loggedInUserId);
            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteSubscription(
        [FromRoute]long id)
    {
        long loggedInUserId = GetUserId();
        try
        {
            await subscriptionService.DeleteSubscriptionAsync(id, loggedInUserId);
            
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }

    [HttpPost("{id}/toggle-autopay")]
    public async Task<ActionResult<SubscriptionResponse>> ToggleAutoPay(
        [FromRoute] long id)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.ToggleAutoPayAsync(id, loggedInUserId);
            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
    }

    [HttpPost("{id}/pay")]
    public async Task<ActionResult<SubscriptionResponse>> ConfirmManualPayment(
        [FromRoute] long id)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var response = await subscriptionService.ConfirmManualPaymentAsync(id, loggedInUserId);
            return Ok(response);
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
    }
}