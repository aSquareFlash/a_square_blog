namespace SquareBlog.Api.Services;

public class SeedDataService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SeedDataService> _logger;

    public SeedDataService(IServiceProvider serviceProvider, ILogger<SeedDataService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<BlogRepository>();
            await repository.SeedIfEmptyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database seeding failed on startup. Check MongoDb:ConnectionString and Atlas Network Access (0.0.0.0/0).");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
