#nullable enable
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

// Uniform pagination envelope: serializes to { "items": [...], "next": "<token>|null" }.
public record PagedResult<T>(System.Collections.Generic.List<T> Items, string? Next);

public partial class APS
{
    // Parses a raw ACC/DM list response and re-wraps it as our uniform pagination
    // envelope: { "items": [...], "next": "<offset|null>" }. `next` is the offset for
    // the following page (opaque token to the frontend), or null when there are no more.
    private static string WrapPage(string json, int offset, int limit)
    {
        JObject root;
        try { root = JObject.Parse(json); }
        catch { return new JObject { ["items"] = new JArray(), ["next"] = null }.ToString(); }

        var items = root["results"] as JArray ?? root["data"] as JArray ?? new JArray();

        string? next = null;
        var pagination = root["pagination"] as JObject;
        var total = pagination?["totalResults"]?.Value<long?>();
        if (total.HasValue)
        {
            if (offset + items.Count < total.Value) next = (offset + limit).ToString();
        }
        else if (root["links"]?["next"] != null)
        {
            next = (offset + limit).ToString();
        }
        else if (items.Count >= limit)
        {
            // No total/links info — assume another page may exist if this one is full.
            next = (offset + limit).ToString();
        }

        return new JObject { ["items"] = items, ["next"] = next }.ToString();
    }

    // Builds an authorized request; optional JSON body for POST/PATCH.
    private HttpRequestMessage AuthorizedRequest(HttpMethod method, string url, string internalToken, string? jsonBody = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
        if (jsonBody != null)
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        return request;
    }

    // Sends a request and returns the raw response body, throwing with the response
    // body included on failure so callers/UI get the real ACC error detail.
    private async Task<string> SendForStringAsync(HttpRequestMessage request)
    {
        using (request)
        {
            var response = await _httpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new Exception($"{(int)response.StatusCode} {response.ReasonPhrase}: {body}");
            return string.IsNullOrWhiteSpace(body) ? "{}" : body;
        }
    }

    private Task<string> GetJsonAsync(string url, string internalToken)
    {
        return SendForStringAsync(AuthorizedRequest(HttpMethod.Get, url, internalToken));
    }

    private Task<string> PostJsonAsync(string url, string jsonBody, string internalToken)
    {
        return SendForStringAsync(AuthorizedRequest(HttpMethod.Post, url, internalToken, jsonBody));
    }
}
