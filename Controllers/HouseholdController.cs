using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SubscriptionManager.Api.DTO;
using SubscriptionManager.Api.Services;

namespace SubscriptionManager.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/households")]
public class HouseholdController(
    IHouseholdService householdService,
    ISubscriptionService subscriptionService,
    IUserService userService) : ControllerBase
{
    private long GetUserId()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return long.Parse(userIdStr!);
    }

    [HttpPost]
    public async Task<ActionResult<HouseholdResponse>> CreateHousehold(
        [FromBody] CreateHouseholdRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            var household = await householdService.CreateHouseholdAsync(loggedInUserId, request.Name ?? "");

            var response = new HouseholdResponse
            {
                Id = household.Id,
                Name = household.Name,
                InviteCode = household.InviteCode,
                AdminId = household.AdminId,
                AdminName = user.FullName,
                CreatedAt = household.CreatedAt,
                ImageUrl = household.HouseholdPicture,
                Members = new List<MemberResponse>
                {
                    new MemberResponse
                    {
                        Id = user.Id,
                        FullName = user.FullName,
                        Email = user.Email,
                        Role = "ADMIN",
                        ProfilePicture = user.ProfilePicture,
                        DateOfBirth = user.DateOfBirth
                    }
                }
            };

            return StatusCode(201, response);
        }
        catch (InvalidOperationException e)
        {
            return BadRequest(new { message = e.Message });
        }
    }

    [HttpPost("join")]
    public async Task<ActionResult<HouseholdResponse>> JoinHousehold(
        [FromBody] JoinHouseholdRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            var response = await householdService.JoinHouseholdWithCodeAsync(request.InviteCode ?? "", loggedInUserId);
            return Ok(response);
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

    [HttpPost("leave")]
    public async Task<ActionResult> LeaveHousehold()
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            await householdService.LeaveHouseholdAsync(loggedInUserId);
            return Ok(new { message = "Successfully left the household." });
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

    [HttpPost("transfer-admin")]
    public async Task<ActionResult> TransferAdmin(
        [FromBody] TransferAdminRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            await householdService.TransferAdminAsync(loggedInUserId, request.NewAdminId);
            return Ok(new { message = "Admin role transferred successfully." });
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

    [HttpDelete]
    public async Task<ActionResult> DeleteHousehold()
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "You are not part of a household." });
            }

            await householdService.DeleteHouseholdAsync(user.HouseholdId.Value, loggedInUserId);
            return Ok(new { message = "Household deleted successfully." });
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

    [HttpPut("name")]
    public async Task<ActionResult> EditHouseholdName(
        [FromBody] EditHouseholdNameRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "You are not part of a household." });
            }

            await householdService.EditHouseholdNameAsync(user.HouseholdId.Value, loggedInUserId, request.Name);
            return Ok(new { message = "Household name edited successfully." });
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

    [HttpPut("image")]
    public async Task<ActionResult> EditHouseholdPicture(
        [FromBody] UpdateImageRequest request)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "You are not part of a household." });
            }

            await householdService.EditHouseholdPictureAsync(user.HouseholdId.Value, loggedInUserId, request.ImageUrl);
            return Ok(new { message = "Household picture edited successfully." });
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
    
    [HttpPost("regenerate-invite")]
    public async Task<ActionResult<HouseholdResponse>> RegenerateInviteCode()
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "User does not belong to a household." });
            }

            // Regenerate the invite code
            await householdService.RegenInviteCodeAsync(user.HouseholdId.Value, loggedInUserId);

            // Fetch and return the updated household response
            var response = await householdService.GetHouseholdForUserAsync(loggedInUserId);
            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("members")]
    public async Task<ActionResult<List<MemberResponse>>> GetMembers()
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "User does not belong to a household." });
            }

            var members = await householdService.GetMembersAsync(user.HouseholdId.Value);
            return Ok(members);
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

    [HttpGet("members/{memberId}/subscriptions")]
    public async Task<ActionResult<List<SubscriptionResponse>>> GetMemberSubscriptions(
        [FromRoute] long memberId)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "User does not belong to a household." });
            }

            var subscriptions = await subscriptionService.GetAllSubscriptionsForUserAsync(memberId, loggedInUserId);
            return Ok(subscriptions);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
    
    [HttpDelete("members/{memberId}")]
    public async Task<ActionResult> RemoveMember(
        [FromRoute] long memberId)
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "User does not belong to a household." });
            }

            await householdService.RemoveMemberByIdAsync(user.HouseholdId.Value, loggedInUserId, memberId);
            return Ok(new { message = "Member removed successfully." });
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

    [HttpGet("my")]
    public async Task<ActionResult<HouseholdResponse>> GetMyHousehold()
    {
        long loggedInUserId = GetUserId();
        try
        {
            var user = await userService.FindByIdAsync(loggedInUserId);
            if (user == null) return NotFound(new { message = "Logged in user not found." });

            if (!user.HouseholdId.HasValue)
            {
                return BadRequest(new { message = "User does not belong to a household." });
            }

            var household = await householdService.GetHouseholdForUserAsync(loggedInUserId);
            return Ok(household);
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