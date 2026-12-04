using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;
using Xunit;

namespace RuralHealthcare.Tests.Services;

/// <summary>
/// Unit tests for AuthService using an in-memory SQLite database so no
/// real PostgreSQL connection is required during CI.
/// </summary>
public class AuthServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "super-secret-key-for-tests-only-32chars!!",
                ["Jwt:Issuer"]   = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience"
            })
            .Build();

        _sut = new AuthService(_context, config);
    }

    public void Dispose() => _context.Dispose();

    // ── HashPassword / VerifyPassword ──────────────────────────────────────

    [Fact]
    public void HashPassword_ProducesNonEmptyHash()
    {
        var hash = _sut.HashPassword("MySecret123!");
        Assert.False(string.IsNullOrEmpty(hash));
    }

    [Fact]
    public void VerifyPassword_ReturnsTrueForCorrectPassword()
    {
        var hash = _sut.HashPassword("Correct123!");
        Assert.True(_sut.VerifyPassword("Correct123!", hash));
    }

    [Fact]
    public void VerifyPassword_ReturnsFalseForWrongPassword()
    {
        var hash = _sut.HashPassword("Correct123!");
        Assert.False(_sut.VerifyPassword("Wrong999!", hash));
    }

    // ── AuthenticateAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task AuthenticateAsync_ReturnsUser_WhenCredentialsAreCorrect()
    {
        var user = SeedUser("nurse@clinic.co.za", "Password1!");
        await _context.SaveChangesAsync();

        var result = await _sut.AuthenticateAsync("nurse@clinic.co.za", "Password1!");

        Assert.NotNull(result);
        Assert.Equal(user.Id, result.Id);
    }

    [Fact]
    public async Task AuthenticateAsync_ReturnsNull_WhenPasswordIsWrong()
    {
        SeedUser("nurse@clinic.co.za", "Password1!");
        await _context.SaveChangesAsync();

        var result = await _sut.AuthenticateAsync("nurse@clinic.co.za", "WrongPass!");

        Assert.Null(result);
    }

    [Fact]
    public async Task AuthenticateAsync_ReturnsNull_WhenEmailDoesNotExist()
    {
        var result = await _sut.AuthenticateAsync("nobody@nowhere.co.za", "Password1!");
        Assert.Null(result);
    }

    [Fact]
    public async Task AuthenticateAsync_IncrementsFailedAttempts_OnBadPassword()
    {
        var user = SeedUser("nurse@clinic.co.za", "Password1!");
        await _context.SaveChangesAsync();

        await _sut.AuthenticateAsync("nurse@clinic.co.za", "WrongPass!");

        Assert.Equal(1, user.FailedLoginAttempts);
    }

    [Fact]
    public async Task AuthenticateAsync_LocksAccount_AfterFiveFailedAttempts()
    {
        var user = SeedUser("nurse@clinic.co.za", "Password1!");
        user.FailedLoginAttempts = 4; // one more will trigger lock
        await _context.SaveChangesAsync();

        await _sut.AuthenticateAsync("nurse@clinic.co.za", "WrongPass!");

        Assert.NotNull(user.LockoutUntil);
        Assert.True(user.LockoutUntil > DateTime.UtcNow);
    }

    [Fact]
    public async Task AuthenticateAsync_ResetsFailedAttempts_OnSuccessfulLogin()
    {
        var user = SeedUser("nurse@clinic.co.za", "Password1!");
        user.FailedLoginAttempts = 2;
        await _context.SaveChangesAsync();

        await _sut.AuthenticateAsync("nurse@clinic.co.za", "Password1!");

        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockoutUntil);
    }

    [Fact]
    public async Task AuthenticateAsync_ReturnsNull_WhenAccountIsLocked()
    {
        var user = SeedUser("nurse@clinic.co.za", "Password1!");
        user.LockoutUntil = DateTime.UtcNow.AddMinutes(10); // already locked
        await _context.SaveChangesAsync();

        var result = await _sut.AuthenticateAsync("nurse@clinic.co.za", "Password1!");

        Assert.Null(result);
    }

    // ── IsLockedOutAsync ───────────────────────────────────────────────────

    [Fact]
    public async Task IsLockedOutAsync_ReturnsTrue_WhenAccountIsLocked()
    {
        var user = SeedUser("locked@clinic.co.za", "Password1!");
        user.LockoutUntil = DateTime.UtcNow.AddMinutes(5);
        await _context.SaveChangesAsync();

        Assert.True(await _sut.IsLockedOutAsync("locked@clinic.co.za"));
    }

    [Fact]
    public async Task IsLockedOutAsync_ReturnsFalse_WhenNotLocked()
    {
        SeedUser("ok@clinic.co.za", "Password1!");
        await _context.SaveChangesAsync();

        Assert.False(await _sut.IsLockedOutAsync("ok@clinic.co.za"));
    }

    [Fact]
    public async Task IsLockedOutAsync_ReturnsFalse_WhenUserDoesNotExist()
    {
        Assert.False(await _sut.IsLockedOutAsync("ghost@nowhere.co.za"));
    }

    // ── ChangePasswordAsync ────────────────────────────────────────────────

    [Fact]
    public async Task ChangePasswordAsync_ReturnsTrue_WhenCurrentPasswordIsCorrect()
    {
        var user = SeedUser("nurse@clinic.co.za", "OldPass1!");
        await _context.SaveChangesAsync();

        var result = await _sut.ChangePasswordAsync(user.Id, "OldPass1!", "NewPass1!");

        Assert.True(result);
        Assert.True(_sut.VerifyPassword("NewPass1!", user.PasswordHash));
    }

    [Fact]
    public async Task ChangePasswordAsync_ReturnsFalse_WhenCurrentPasswordIsWrong()
    {
        var user = SeedUser("nurse@clinic.co.za", "OldPass1!");
        await _context.SaveChangesAsync();

        var result = await _sut.ChangePasswordAsync(user.Id, "WrongOld!", "NewPass1!");

        Assert.False(result);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private User SeedUser(string email, string password)
    {
        var user = new User
        {
            Id           = Guid.NewGuid(),
            Email        = email,
            PasswordHash = _sut.HashPassword(password),
            FirstName    = "Test",
            LastName     = "User",
            Role         = "health_worker",
            IsActive     = true,
            CreatedAt    = DateTime.UtcNow
        };
        _context.Users.Add(user);
        return user;
    }
}
