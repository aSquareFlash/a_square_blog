using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Bson;
using MongoDB.Driver;
using SquareBlog.Api.Models;
using SquareBlog.Api.Options;
using SquareBlog.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.Configure<MongoDbOptions>(
    builder.Configuration.GetSection(MongoDbOptions.SectionName));
builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<CloudinaryOptions>(
    builder.Configuration.GetSection(CloudinaryOptions.SectionName));

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
var envOrigins = (builder.Configuration["ALLOWED_ORIGINS"] ?? string.Empty)
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

var allowedOrigins = configuredOrigins
    .Concat(envOrigins)
    .Append("http://localhost:4200")
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddSingleton<BlogRepository>();
builder.Services.AddSingleton<IUserStore, MongoUserStore>();
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddHostedService<SeedDataService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("CanWritePosts", policy => policy.RequireRole(AppRoles.Writers));
    options.AddPolicy("CanModeratePosts", policy => policy.RequireRole(AppRoles.Admin));
});
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("client", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

app.UseCors("client");

if (!app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(port))
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", async (IOptions<MongoDbOptions> mongoOptions) =>
{
    var settings = mongoOptions.Value;
    var uri = settings.ConnectionString ?? string.Empty;
    var configSource = uri.Contains("localhost", StringComparison.OrdinalIgnoreCase) || uri.Contains("127.0.0.1")
        ? "localhost-default"
        : uri.StartsWith("mongodb+srv://", StringComparison.OrdinalIgnoreCase)
            ? "atlas-srv"
            : "custom";

    try
    {
        var clientSettings = MongoClientSettings.FromConnectionString(uri);
        clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        var client = new MongoClient(clientSettings);
        await client.GetDatabase(settings.DatabaseName).RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
        return Results.Ok(new { status = "ok", service = "SquareBlog.Api", dbConnected = true, configSource });
    }
    catch (Exception ex)
    {
        return Results.Ok(new
        {
            status = "degraded",
            service = "SquareBlog.Api",
            dbConnected = false,
            configSource,
            errorType = ex.GetType().Name,
            error = ex.Message
        });
    }
});
app.MapControllers();

app.Run();
