namespace SquareBlog.Api.Contracts;

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;

    public AuthUserResponse User { get; set; } = new();
}
