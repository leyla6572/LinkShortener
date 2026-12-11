
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace LinkShortener.Web.Services;

public sealed class GoogleSafeBrowsingService : ISafeBrowsingService
{
    private const string Endpoint =
        "https://safebrowsing.googleapis.com/v4/threatMatches:find";

    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public GoogleSafeBrowsingService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<SafeBrowsingCheckResult> CheckUrlAsync(
        string url,
        CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["GoogleSafeBrowsing:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(url))
        {
            return new SafeBrowsingCheckResult(
                SafeBrowsingCheckStatus.Failed);
        }

        var request = new SafeBrowsingRequest
        {
            Client = new SafeBrowsingClient
            {
                ClientId = "LinkShortener",
                ClientVersion = "1.0.0"
            },
            ThreatInfo = new SafeBrowsingThreatInfo
            {
                ThreatTypes = new[]
                {
                    "MALWARE",
                    "SOCIAL_ENGINEERING",
                    "UNWANTED_SOFTWARE",
                    "POTENTIALLY_HARMFUL_APPLICATION"
                },
                PlatformTypes = new[] { "ANY_PLATFORM" },
                ThreatEntryTypes = new[] { "URL" },
                ThreatEntries = new[]
                {
                    new SafeBrowsingThreatEntry { Url = url }
                }
            }
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                $"{Endpoint}?key={Uri.EscapeDataString(apiKey)}",
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new SafeBrowsingCheckResult(
                    SafeBrowsingCheckStatus.Failed);
            }

            var result =
                await response.Content.ReadFromJsonAsync<SafeBrowsingResponse>(
                    cancellationToken);

            return result?.Matches is { Count: > 0 }
                ? new SafeBrowsingCheckResult(SafeBrowsingCheckStatus.Threat)
                : new SafeBrowsingCheckResult(SafeBrowsingCheckStatus.Safe);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new SafeBrowsingCheckResult(
                SafeBrowsingCheckStatus.Failed);
        }
        catch (HttpRequestException)
        {
            return new SafeBrowsingCheckResult(
                SafeBrowsingCheckStatus.Failed);
        }
        catch (JsonException)
        {
            return new SafeBrowsingCheckResult(
                SafeBrowsingCheckStatus.Failed);
        }
    }

    private sealed class SafeBrowsingRequest
    {
        [JsonPropertyName("client")]
        public SafeBrowsingClient Client { get; set; } = null!;

        [JsonPropertyName("threatInfo")]
        public SafeBrowsingThreatInfo ThreatInfo { get; set; } = null!;
    }

    private sealed class SafeBrowsingClient
    {
        [JsonPropertyName("clientId")]
        public string ClientId { get; set; } = null!;

        [JsonPropertyName("clientVersion")]
        public string ClientVersion { get; set; } = null!;
    }

    private sealed class SafeBrowsingThreatInfo
    {
        [JsonPropertyName("threatTypes")]
        public string[] ThreatTypes { get; set; } = Array.Empty<string>();

        [JsonPropertyName("platformTypes")]
        public string[] PlatformTypes { get; set; } = Array.Empty<string>();

        [JsonPropertyName("threatEntryTypes")]
        public string[] ThreatEntryTypes { get; set; } = Array.Empty<string>();

        [JsonPropertyName("threatEntries")]
        public SafeBrowsingThreatEntry[] ThreatEntries { get; set; } =
            Array.Empty<SafeBrowsingThreatEntry>();
    }

    private sealed class SafeBrowsingThreatEntry
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = null!;
    }

    private sealed class SafeBrowsingResponse
    {
        [JsonPropertyName("matches")]
        public List<SafeBrowsingMatch>? Matches { get; set; }
    }

    private sealed class SafeBrowsingMatch
    {
        [JsonPropertyName("threatType")]
        public string? ThreatType { get; set; }
    }
}
