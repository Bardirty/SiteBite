using System.Net;
using System.Net.Http.Json;

namespace SiteBite.E2ETests;

internal sealed class SiteBiteApiClient : IAsyncDisposable
{
    private readonly HttpClient _httpClient;
    private readonly List<Guid> _createdLinkIds = [];

    public SiteBiteApiClient()
    {
        var apiUrl = Environment.GetEnvironmentVariable("SITEBITE_API_URL")
                     ?? "http://localhost:8081";
        var baseAddress = new Uri(apiUrl.TrimEnd('/') + "/");

        if (baseAddress.Scheme != Uri.UriSchemeHttp || !baseAddress.IsLoopback)
        {
            throw new InvalidOperationException(
                "E2E tests only allow a local HTTP API endpoint. " +
                "Set SITEBITE_API_URL to a loopback URL such as http://localhost:8081.");
        }

        var handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            AllowAutoRedirect = false
        };

        _httpClient = new HttpClient(handler)
        {
            BaseAddress = baseAddress,
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    public async Task<LinkResponse> CreateLinkAsync(string originalUrl)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/links",
            new { originalUrl });

        if (response.StatusCode != HttpStatusCode.Created)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new Xunit.Sdk.XunitException(
                $"Expected {(int)HttpStatusCode.Created}, received {(int)response.StatusCode}. Body: {body}");
        }

        var link = await response.Content.ReadFromJsonAsync<LinkResponse>();
        Assert.NotNull(link);

        if (link.Id != Guid.Empty)
        {
            _createdLinkIds.Add(link.Id);
        }

        return link;
    }

    public Task<HttpResponseMessage> GetLinkAsync(Guid id) =>
        _httpClient.GetAsync($"api/links/{id}");

    public Task<HttpResponseMessage> GetLinksAsync() =>
        _httpClient.GetAsync("api/links");

    public Task<HttpResponseMessage> UpdateLinkAsync(Guid id, string originalUrl) =>
        _httpClient.PutAsJsonAsync(
            $"api/links/{id}",
            new { originalUrl });

    public Task<HttpResponseMessage> DeleteLinkAsync(Guid id) =>
        _httpClient.DeleteAsync($"api/links/{id}");

    public Task<HttpResponseMessage> RedirectAsync(string shortCode) =>
        _httpClient.GetAsync(shortCode);

    public Task<HttpResponseMessage> GetStatsAsync(Guid linkId) =>
        _httpClient.GetAsync($"api/analytics/links/{linkId}/stats");

    public Task<HttpResponseMessage> GetDailyStatsAsync(Guid linkId) =>
        _httpClient.GetAsync($"api/analytics/links/{linkId}/stats/daily");

    public async Task<HttpResponseMessage> PostRawAsync(string body, string mediaType)
    {
        using var content = new StringContent(
            body,
            System.Text.Encoding.UTF8,
            mediaType);
        return await _httpClient.PostAsync("api/links", content);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var id in _createdLinkIds)
        {
            try
            {
                using var response = await _httpClient.DeleteAsync($"api/links/{id}");
            }
            catch (HttpRequestException)
            {
                // The service may intentionally be unavailable in a resilience test.
            }
            catch (TaskCanceledException)
            {
                // Do not hide the test result if the API is already stopping.
            }
        }

        _httpClient.Dispose();
    }
}

internal sealed record LinkResponse(
    Guid Id,
    string OriginalUrl,
    string ShortCode,
    string ShortUrl,
    DateTime CreatedAt,
    DateTime? ExpiresAt,
    bool IsActive);

internal sealed record LinkStatsResponse(
    Guid LinkId,
    int TotalClicks,
    int ClicksToday,
    int ClicksLast7Days,
    int ClicksLast30Days);

internal sealed record DailyClickStatsResponse(DateOnly Date, int Clicks);

