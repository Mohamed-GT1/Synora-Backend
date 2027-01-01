using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Infrastructure.Authentication;
using Synora.Infrastructure.Time;

namespace Synora.Tests.UnitTests;

public class AuthSecurityTests
{
    private static readonly User SampleUser = new()
    {
        UserId = 42,
        FirstName = "Omar",
        LastName = "Ali",
        UniversityId = "STU001",
        Email = "omar@graduation.test",
        Role = UserRole.Student,
        AccountStatus = AccountStatus.Active
    };

    [Fact]
    public void PasswordHasher_HashesAndVerifies_WithUniqueSalts()
    {
        var hasher = new PasswordHasherService();

        var hash1 = hasher.HashPassword(SampleUser, "StrongPass!123");
        var hash2 = hasher.HashPassword(SampleUser, "StrongPass!123");

        Assert.NotEqual("StrongPass!123", hash1);
        Assert.NotEqual(hash1, hash2);
        Assert.True(hasher.VerifyPassword(SampleUser, hash1, "StrongPass!123"));
        Assert.False(hasher.VerifyPassword(SampleUser, hash1, "WrongPassword!"));
    }

    [Fact]
    public void PasswordHasher_SafelyRejectsPlaceholderAndMalformedHashes()
    {
        var hasher = new PasswordHasherService();

        Assert.False(hasher.VerifyPassword(SampleUser, PasswordHasherService.PlaceholderHash, "anything"));
        Assert.False(hasher.VerifyPassword(SampleUser, "not-valid-base64!!!", "anything"));
        Assert.False(hasher.VerifyPassword(SampleUser, string.Empty, "anything"));
    }

    [Fact]
    public void JwtTokenService_CreatesValidSignedAccessTokenWithExpectedClaims()
    {
        const string secret = "ThisIsATestSecretKeyWithMoreThan32CharactersLong!12345";
        var options = Options.Create(new JwtOptions
        {
            Issuer = "Synora.API",
            Audience = "Synora.Clients",
            SecretKey = secret,
            AccessTokenExpirationMinutes = 30,
            RefreshTokenExpirationDays = 14
        });
        var service = new JwtTokenService(options, new DateTimeProvider());

        var (token, expiresAtUtc) = service.CreateAccessToken(SampleUser);

        Assert.Equal(DateTimeKind.Utc, expiresAtUtc.Kind);
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "Synora.API",
            ValidAudience = "Synora.Clients",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            ClockSkew = TimeSpan.FromSeconds(5)
        }, out _);

        Assert.Equal("42", principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal("Student", principal.FindFirstValue(ClaimTypes.Role));
        Assert.Equal("omar@graduation.test", principal.FindFirstValue(ClaimTypes.Email));
    }

    [Fact]
    public void JwtTokenService_RefreshTokenIsRandomAndHashedDeterministically()
    {
        var options = Options.Create(new JwtOptions
        {
            SecretKey = "ThisIsATestSecretKeyWithMoreThan32CharactersLong!12345"
        });
        var service = new JwtTokenService(options, new DateTimeProvider());

        var token1 = service.GenerateRefreshToken();
        var token2 = service.GenerateRefreshToken();
        var hash1a = service.HashRefreshToken(token1);
        var hash1b = service.HashRefreshToken(token1);

        Assert.NotEqual(token1, token2);
        Assert.NotEqual(token1, hash1a);
        Assert.Equal(hash1a, hash1b);
        Assert.Equal(64, hash1a.Length); // SHA-256 hex length
    }

    [Fact]
    public void JwtTokenService_ThrowsWhenSecretKeyIsMissingOrTooShort()
    {
        var options = Options.Create(new JwtOptions { SecretKey = "short" });
        var service = new JwtTokenService(options, new DateTimeProvider());

        Assert.Throws<InvalidOperationException>(() => service.CreateAccessToken(SampleUser));
    }
}
