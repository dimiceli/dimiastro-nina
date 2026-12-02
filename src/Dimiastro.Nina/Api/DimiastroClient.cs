using System;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Dimiastro.Nina.Api;

/// <summary>A call refused or failed, with a message for the user (never containing the key).</summary>
public sealed class DimiastroApiException(string message, HttpStatusCode? status = null) : Exception(message) {
    public HttpStatusCode? Status { get; } = status;
    public bool InvalidKey => Status == HttpStatusCode.Unauthorized;
}

/// <summary>
/// The dimiastro API, authenticated with a personal key (Authorization: Bearer dimi_…). Stateless: no cookie, the key
/// is sent on each request, so revoking it on dimiastro.com cuts access at once.
/// </summary>
public sealed class DimiastroClient {
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private readonly Uri server;
    private readonly string apiKey;

    public DimiastroClient(string serverUrl, string apiKey) {
        server = new Uri(serverUrl.TrimEnd('/') + "/");
        this.apiKey = apiKey;
    }

    public Task<Me> GetMeAsync(CancellationToken token = default) => GetAsync<Me>("api/auth/me", token);

    /// <summary>The account's list, ordered like « Ma liste » (tonight first), at the user's current dimiastro place.</summary>
    public Task<TargetsResponse> GetTargetsAsync(CancellationToken token = default) => GetAsync<TargetsResponse>("api/nina/targets", token);

    private async Task<T> GetAsync<T>(string path, CancellationToken token) {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(server, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        // the API answers labels and messages in the user's language (French or English)
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr" ? "fr" : "en"));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("dimiastro-nina", typeof(DimiastroClient).Assembly.GetName().Version?.ToString(3) ?? "0"));

        HttpResponseMessage response;
        try {
            response = await Http.SendAsync(request, token).ConfigureAwait(false);
        } catch (OperationCanceledException) when (!token.IsCancellationRequested) {
            throw new DimiastroApiException($"{server.Host} did not answer in time.");
        } catch (HttpRequestException e) {
            throw new DimiastroApiException($"Cannot reach {server.Host}: {e.Message}");
        }
        using (response) {
            if (response.StatusCode == HttpStatusCode.Unauthorized) {
                throw new DimiastroApiException("The API key was refused (revoked or mistyped). Create a new one on dimiastro.com, account menu, API keys.", response.StatusCode);
            }
            if (response.StatusCode == HttpStatusCode.TooManyRequests) {
                throw new DimiastroApiException("Too many requests to dimiastro: try again in a minute.", response.StatusCode);
            }
            if (!response.IsSuccessStatusCode) {
                throw new DimiastroApiException($"dimiastro answered {(int)response.StatusCode} {response.ReasonPhrase}.", response.StatusCode);
            }
            var body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            try {
                return JsonSerializer.Deserialize<T>(body, Json) ?? throw new JsonException("empty body");
            } catch (JsonException) {
                throw new DimiastroApiException("Unexpected answer from dimiastro (is the server address right?).");
            }
        }
    }
}
