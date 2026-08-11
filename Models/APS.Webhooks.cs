#nullable enable
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public record WebhookHook(string HookId, string System, string Event, string Status, string CallbackUrl, string Project);

public partial class APS
{
    public const string IssuesWebhookSystem = "autodesk.construction.issues";
    public static readonly string[] IssuesWebhookEvents = { "issue.created-1.0", "issue.updated-1.0" };

    public string GetWebhookSecret()
    {
        return Environment.GetEnvironmentVariable("APS_WEBHOOK_SECRET") ?? "default-secret";
    }

    private bool WebhookSecretConfigured()
    {
        var secret = GetWebhookSecret();
        return !string.IsNullOrEmpty(secret) && secret != "default-secret";
    }

    /// <summary>
    /// Verifies the APS webhook signature (HMAC-SHA1 hex of the raw payload, sent in the
    /// x-adsk-signature header as "sha1hash=..."). Only meaningful when a hook was created
    /// with a token equal to APS_WEBHOOK_SECRET.
    /// </summary>
    public bool VerifyWebhookSignature(string payload, string signature)
    {
        var secret = GetWebhookSecret();
        var key = Encoding.UTF8.GetBytes(secret);

        // Header may arrive as "sha1hash=<hex>" or just "<hex>".
        var provided = signature;
        var eq = provided.IndexOf('=');
        if (eq >= 0)
            provided = provided.Substring(eq + 1);

        using var hmac = new HMACSHA1(key);
        var hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        var computed = Convert.ToHexString(hashBytes).ToLowerInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(provided.ToLowerInvariant())
        );
    }

    public string GetWebhookEventLogPath()
    {
        var path = Environment.GetEnvironmentVariable("APS_WEBHOOK_LOG_PATH") ?? "logs/webhook-events.log";

        var directory = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !System.IO.Directory.Exists(directory))
        {
            System.IO.Directory.CreateDirectory(directory);
        }

        return path;
    }

    // --- Hook management --------------------------------------------------

    public async Task<string> CreateHook(string eventName, string callbackUrl, string projectId, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetWebhooksApiUrl(region)}/systems/{IssuesWebhookSystem}/events/{eventName}/hooks";

        var payload = new JObject
        {
            ["callbackUrl"] = callbackUrl,
            ["scope"] = new JObject { ["project"] = NormalizeId(projectId) },
            ["hookAttribute"] = new JObject { ["createdBy"] = "aps-simple-viewer" }
        };
        if (WebhookSecretConfigured())
            payload["token"] = GetWebhookSecret();

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
        request.Content = new StringContent(payload.ToString(), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new Exception($"{(int)response.StatusCode} {response.ReasonPhrase}: {body}");

        // Hook id may come back in the body or the Location header.
        if (!string.IsNullOrWhiteSpace(body))
        {
            var json = JObject.Parse(body);
            var id = json["hook_id"]?.Value<string>() ?? json["hookId"]?.Value<string>();
            if (!string.IsNullOrEmpty(id))
                return id!;
        }
        if (response.Headers.Location != null)
        {
            var segments = response.Headers.Location.Segments;
            if (segments.Length > 0)
                return segments[^1].TrimEnd('/');
        }
        return "";
    }

    public async Task<IEnumerable<WebhookHook>> ListHooks(string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetWebhooksApiUrl(region)}/systems/{IssuesWebhookSystem}/hooks";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);

        var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new Exception($"{(int)response.StatusCode} {response.ReasonPhrase}: {body}");

        var hooks = new List<WebhookHook>();
        var json = JObject.Parse(body);
        if (json["data"] is JArray data)
        {
            foreach (var item in data)
            {
                if (item is not JObject obj) continue;
                hooks.Add(new WebhookHook(
                    obj["hookId"]?.Value<string>() ?? obj["hook_id"]?.Value<string>() ?? "",
                    obj["system"]?.Value<string>() ?? IssuesWebhookSystem,
                    obj["event"]?.Value<string>() ?? "",
                    obj["status"]?.Value<string>() ?? "",
                    obj["callbackUrl"]?.Value<string>() ?? "",
                    obj["scope"]?["project"]?.Value<string>() ?? ""
                ));
            }
        }
        return hooks;
    }

    public async Task DeleteHook(string eventName, string hookId, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetWebhooksApiUrl(region)}/systems/{IssuesWebhookSystem}/events/{eventName}/hooks/{hookId}";

        using var request = new HttpRequestMessage(HttpMethod.Delete, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new Exception($"{(int)response.StatusCode} {response.ReasonPhrase}: {body}");
        }
    }
}
