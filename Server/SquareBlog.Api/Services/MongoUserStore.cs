using Microsoft.Extensions.Options;
using MongoDB.Driver;
using SquareBlog.Api.Models;
using SquareBlog.Api.Options;

namespace SquareBlog.Api.Services;

public class MongoUserStore : IUserStore
{
    private readonly IMongoCollection<AppUser> _users;

    public MongoUserStore(IOptions<MongoDbOptions> options)
    {
        var settings = options.Value;
        var client = new MongoClient(settings.ConnectionString);
        var database = client.GetDatabase(settings.DatabaseName);
        _users = database.GetCollection<AppUser>(settings.UsersCollectionName);
    }

    public async Task<AppUser?> FindByUsernameOrEmailAsync(string usernameOrEmail)
    {
        var normalized = usernameOrEmail.Trim().ToLowerInvariant();
        return await _users.Find(user => user.Username == normalized || user.Email == normalized).FirstOrDefaultAsync();
    }

    public async Task<AppUser?> FindByUsernameAsync(string username)
    {
        var normalized = username.Trim().ToLowerInvariant();
        return await _users.Find(user => user.Username == normalized).FirstOrDefaultAsync();
    }

    public async Task<AppUser?> FindByEmailAsync(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return await _users.Find(user => user.Email == normalized).FirstOrDefaultAsync();
    }

    public async Task<AppUser> CreateAsync(AppUser user)
    {
        await _users.InsertOneAsync(user);
        return user;
    }
}
