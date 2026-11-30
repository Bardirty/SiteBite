using Microsoft.EntityFrameworkCore;
using SiteBite.Infrastructure.Persistence;
using SiteBite.Core.Interfaces;
using SiteBite.Infrastructure.Services;
using System.Threading.RateLimiting;
using SiteBite.Api.Exceptions;
using SiteBite.Api.Health;
using SiteBite.Api.Middleware;
using SiteBite.Infrastructure.Analytics;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddSingleton<IShortCodeGenerator, RandomShortCodeGenerator>();

builder.Services.AddScoped<ILinkService, LinkService>();

builder.Services.AddScoped<ISessionService, SessionService>();

builder.Services.AddRateLimiter(options =>
{
    var permitLimit = builder.Configuration.GetValue(
        "RateLimiting:CreateLink:PermitLimit",
        5);
    var windowSeconds = builder.Configuration.GetValue(
        "RateLimiting:CreateLink:WindowSeconds",
        60);

    options.AddPolicy("create-link", httpContext =>
    {
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString()
                        ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            ipAddress,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services
    .AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

builder.Services.AddHttpClient<IAnalyticsService, AnalyticsService>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["Analytics:BaseUrl"]!);
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
}

app.UseExceptionHandler();
app.UseMiddleware<SecurityHeadersMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
