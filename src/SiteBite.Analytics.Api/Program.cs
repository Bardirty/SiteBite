using Microsoft.EntityFrameworkCore;
using SiteBite.Analytics.Api.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AnalyticsDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("AnalyticsConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();
    await dbContext.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapGet("/health", async (AnalyticsDbContext dbContext) =>
{
    var isHealthy = await dbContext.Database.CanConnectAsync();

    return isHealthy
        ? Results.Ok(new { status = "Healthy" })
        : Results.StatusCode(503);
});

app.MapControllers();

app.Run();
