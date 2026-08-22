using Microsoft.IdentityModel.Tokens;
using RuralHealthcare.Core.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace RuralHealthcare.Web.Services;

public class JwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }

    /// <summary>Signs a JWT access token (15-minute lifetime) for the given user.</summary>
    public string GenerateAccessToken(User user, Guid? patientId = null)
    {
        var secret = _config["Jwt:Secret"]
            ?? throw new InvalidOperationException("Jwt:Secret is not configured.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, user.Role),
            new("firstName", user.FirstName),
            new("lastName", user.LastName),
        };

        if (user.ClinicId.HasValue)
            claims.Add(new Claim("clinicId", user.ClinicId.Value.ToString()));

        if (patientId.HasValue)
            claims.Add(new Claim("patientId", patientId.Value.ToString()));

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"] ?? "LifeCareAssist",
            audience: _config["Jwt:Audience"] ?? "LifeCareAssistMobile",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(
                int.TryParse(_config["Jwt:AccessTokenExpiryMinutes"], out var m) ? m : 15),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Generates a cryptographically random refresh token (opaque string).</summary>
    public static string GenerateRefreshToken()
    {
        var bytes = new byte[64];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes);
    }

    /// <summary>
    /// Reads (but does NOT validate) a JWT to extract the user ID after the access token
    /// has expired — used only during the refresh flow where we already validated the
    /// refresh token stored in the DB.
    /// </summary>
    public Guid? GetUserIdFromExpiredToken(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);
            var sub = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
            return sub is not null && Guid.TryParse(sub, out var id) ? id : null;
        }
        catch
        {
            return null;
        }
    }
}
