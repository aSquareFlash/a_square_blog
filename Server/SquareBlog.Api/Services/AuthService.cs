using SquareBlog.Api.Contracts;
using SquareBlog.Api.Models;

namespace SquareBlog.Api.Services;

public class AuthService
{
    private readonly IUserStore _userStore;
    private readonly PasswordHasher _passwordHasher;
    private readonly JwtTokenService _jwtTokenService;

    public AuthService(IUserStore userStore, PasswordHasher passwordHasher, JwtTokenService jwtTokenService)
    {
        _userStore = userStore;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<(bool Success, string? Error, AuthResponse? Payload)> RegisterAsync(RegisterUserRequest request)
    {
        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var fullName = request.FullName.Trim();
        var role = AppRoles.Normalize(request.Role);

        if (role == AppRoles.Admin)
        {
            return (false, "Admin accounts cannot be created from public registration.", null);
        }

        if (await _userStore.FindByUsernameAsync(normalizedUsername) is not null)
        {
            return (false, "This username is already registered.", null);
        }

        if (await _userStore.FindByEmailAsync(normalizedEmail) is not null)
        {
            return (false, "This email is already registered.", null);
        }

        var (hash, salt) = _passwordHasher.HashPassword(request.Password);
        var user = new AppUser
        {
            Username = normalizedUsername,
            Email = normalizedEmail,
            FullName = fullName,
            Role = role,
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _userStore.CreateAsync(user);
        return (true, null, BuildAuthResponse(user));
    }

    public async Task<(bool Success, string? Error, AuthResponse? Payload)> LoginAsync(LoginRequest request)
    {
        var user = await _userStore.FindByUsernameOrEmailAsync(request.UsernameOrEmail);
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            return (false, "Invalid username/email or password.", null);
        }

        return (true, null, BuildAuthResponse(user));
    }

    private AuthResponse BuildAuthResponse(AppUser user)
    {
        return new AuthResponse
        {
            Token = _jwtTokenService.CreateToken(user),
            User = MapUser(user)
        };
    }

    private static AuthUserResponse MapUser(AppUser user)
    {
        return new AuthUserResponse
        {
            Id = user.Id ?? string.Empty,
            Username = user.Username,
            Email = user.Email,
            FullName = user.FullName,
            Role = AppRoles.Normalize(user.Role),
            CreatedAtUtc = user.CreatedAtUtc
        };
    }
}
