using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SiteBite.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace SiteBite.IntegrationTests;

public sealed class PostgreSqlTestEnvironment : IAsyncDisposable
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:16-alpine").Build();

    public PostgreSqlWebApplicationFactory Factory { get; private set; } = null!;
    
    public string ConnectionString => _postgres.GetConnectionString();

    public static async Task<PostgreSqlTestEnvironment> CreateAsync()
    {
        var environment = new PostgreSqlTestEnvironment();

        try
        {
            await environment.InitializeAsync();
            return environment;
        }
        catch
        {
            await environment.DisposeAsync();
            throw;
        }
    }

    private async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Factory = new PostgreSqlWebApplicationFactory(
            _postgres.GetConnectionString());

        await using var scope = Factory.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        await dbContext.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        Factory?.Dispose();

        await _postgres.DisposeAsync();
    }
}