using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;

namespace SiteBite.E2ETests;

public sealed class ResilienceE2ETests
{
    [Fact]
    public async Task MainApi_ShouldContinueCreatingAndRedirectingWhenAnalyticsIsStopped()
    {
        await using var api = new SiteBiteApiClient();
        var compose = E2ECompose.Find();
        await compose.RunAsync("stop", "analytics-api");

        try
        {
            var link = await api.CreateLinkAsync("https://example.com/analytics-down");
            using var redirect = await api.RedirectAsync(link.ShortCode);
            using var statsWhileDown = await api.GetStatsAsync(link.Id);

            Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
            Assert.Equal(new Uri(link.OriginalUrl), redirect.Headers.Location);
            Assert.Equal(HttpStatusCode.InternalServerError, statsWhileDown.StatusCode);
        }
        finally
        {
            await compose.RunAsync("start", "analytics-api");
        }

        await compose.WaitForAnalyticsAsync(TimeSpan.FromSeconds(30));

        var restoredLink = await api.CreateLinkAsync("https://example.com/analytics-restored");
        using var restoredRedirect = await api.RedirectAsync(restoredLink.ShortCode);
        Assert.Equal(HttpStatusCode.Redirect, restoredRedirect.StatusCode);

        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            using var statsResponse = await api.GetStatsAsync(restoredLink.Id);
            if (statsResponse.StatusCode == HttpStatusCode.OK)
            {
                var stats = await statsResponse.Content.ReadFromJsonAsync<LinkStatsResponse>();
                Assert.NotNull(stats);
                Assert.Equal(1, stats.TotalClicks);
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }

        throw new Xunit.Sdk.XunitException("Analytics API did not recover within 20 seconds.");
    }
}

internal sealed class E2ECompose
{
    private readonly string _root;

    private E2ECompose(string root) => _root = root;

    public static E2ECompose Find()
    {
        var configuredProject = Environment.GetEnvironmentVariable("SITEBITE_COMPOSE_PROJECT");
        if (configuredProject is not null && configuredProject != "sitebite-e2e")
        {
            throw new InvalidOperationException(
                "Resilience tests may only control the sitebite-e2e Compose project.");
        }

        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "compose.e2e.yaml")))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new DirectoryNotFoundException("Could not locate compose.e2e.yaml from the test working directory.");
        }

        return new E2ECompose(directory.FullName);
    }

    public async Task RunAsync(params string[] arguments)
    {
        var start = new ProcessStartInfo("docker")
        {
            WorkingDirectory = _root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        start.ArgumentList.Add("compose");
        start.ArgumentList.Add("--project-name");
        start.ArgumentList.Add("sitebite-e2e");
        start.ArgumentList.Add("--file");
        start.ArgumentList.Add("compose.e2e.yaml");
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException("Could not start Docker Compose.");
        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
        {
            throw new Xunit.Sdk.XunitException(
                $"Docker Compose {string.Join(' ', arguments)} failed: {output}\n{error}");
        }
    }

    public async Task WaitForAnalyticsAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                await RunAsync(
                    "exec",
                    "--no-TTY",
                    "analytics-api",
                    "curl",
                    "--fail",
                    "--silent",
                    "http://localhost:8080/health");
                return;
            }
            catch (Xunit.Sdk.XunitException)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500));
            }
        }

        throw new Xunit.Sdk.XunitException(
            $"Analytics API did not become healthy within {timeout}.");
    }
}
