using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using SubscriptionManager.Api.models;

namespace SubscriptionManager.Api.Security;

public class JwtService
{
    private readonly SymmetricSecurityKey _signInKey;

    public JwtService(IConfiguration configuration)
    {
        var secretKeyBase64 = configuration["Jwt:SecretKeyBase64"]
            ?? throw new InvalidOperationException("JWT secret key is not configured. Set 'Jwt:SecretKeyBase64' in appsettings.");
        var keyBytes = Convert.FromBase64String(secretKeyBase64);
        _signInKey = new SymmetricSecurityKey(keyBytes);
    }

    public string GenerateToken(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new("HouseholdId", user.HouseholdId?.ToString() ?? string.Empty),
            new("IsAdmin", user.IsHouseholdAdmin.ToString())
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddDays(1),
            SigningCredentials = new SigningCredentials(_signInKey, SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public string? ExtractUsername(string token)
    {
        return ExtractClaim(token, ClaimTypes.Name);
    }

    public string? ExtractClaim(string token, string claimType)
    {
        var claimsPrincipal = ValidateAndGetPrincipal(token);
        return claimsPrincipal?.FindFirst(claimType)?.Value;
    }

    public bool IsTokenValid(string token, User user)
    {
        var username = ExtractUsername(token);
        return username == user.Email && !IsTokenExpired(token);
    }

    private bool IsTokenExpired(string token)
    {
        var principal = ValidateAndGetPrincipal(token);
        if (principal == null) return true;

        var expClaim = principal.FindFirst("exp")?.Value;
        if (string.IsNullOrEmpty(expClaim)) return true;

        if (long.TryParse(expClaim, out var expSeconds))
        {
            var expirationTime = DateTimeOffset.FromUnixTimeSeconds(expSeconds).UtcDateTime;
            return expirationTime < DateTime.UtcNow;
        }

        return true;
    }

    private ClaimsPrincipal? ValidateAndGetPrincipal(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _signInKey,
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };

        try
        {
            return tokenHandler.ValidateToken(token, validationParameters, out _);
        }
        catch
        {
            return null;
        }
    }
}
