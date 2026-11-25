using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SiteBite.Infrastructure.Persistence;

namespace SiteBite.IntegrationTests;

public class SiteBiteWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly string _databaseName =
        $"SiteBiteTests_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["PublicBaseUrl"] = "https://sitebite.test"
                });
        });

        builder.ConfigureServices(services =>
        {
            var dbContextConfiguration = services.SingleOrDefault(
                descriptor =>
                    descriptor.ServiceType ==
                    typeof(IDbContextOptionsConfiguration<AppDbContext>));

            if (dbContextConfiguration is not null)
            {
                services.Remove(dbContextConfiguration);
            }

            services.AddDbContext<AppDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
            });
        });
    }
}