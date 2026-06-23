using SquareBlog.Api.Models;

namespace SquareBlog.Api.Services;

public interface IUserStore
{
    Task<AppUser?> FindByUsernameOrEmailAsync(string usernameOrEmail);

    Task<AppUser?> FindByUsernameAsync(string username);

    Task<AppUser?> FindByEmailAsync(string email);

    Task<AppUser> CreateAsync(AppUser user);
}
