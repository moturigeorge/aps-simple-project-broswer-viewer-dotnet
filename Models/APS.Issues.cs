#nullable enable
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public record IssueSubtype(string Id, string Title);
public record IssueType(string Id, string Title, List<IssueSubtype> Subtypes);
public record Issue(
    string Id,
    long? DisplayId,
    string Title,
    string Description,
    string Status,
    string IssueSubtypeId,
    string AssignedTo,
    string DueDate,
    string CreatedAt
);

public partial class APS
{
    private static Issue MapIssue(JObject j)
    {
        return new Issue(
            j["id"]?.Value<string>() ?? "",
            j["displayId"]?.Value<long?>(),
            j["title"]?.Value<string>() ?? "",
            j["description"]?.Value<string>() ?? "",
            j["status"]?.Value<string>() ?? "",
            j["issueSubtypeId"]?.Value<string>() ?? "",
            j["assignedTo"]?.Value<string>() ?? "",
            j["dueDate"]?.Value<string>() ?? "",
            j["createdAt"]?.Value<string>() ?? ""
        );
    }

    // Reads the body on failure so callers get the ACC error detail, not just a status code.
    private async Task<JObject> SendIssuesRequestAsync(HttpRequestMessage request)
    {
        var response = await _httpClient.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new Exception($"{(int)response.StatusCode} {response.ReasonPhrase}: {body}");
        return string.IsNullOrWhiteSpace(body) ? new JObject() : JObject.Parse(body);
    }

    public async Task<PagedResult<Issue>> GetIssues(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/issues/v1/projects/{NormalizeId(projectId)}/issues?limit={limit}&offset={offset}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);

        var json = await SendIssuesRequestAsync(request);
        var issues = new List<Issue>();
        if (json["results"] is JArray results)
        {
            foreach (var item in results)
                if (item is JObject obj)
                    issues.Add(MapIssue(obj));
        }

        var total = json["pagination"]?["totalResults"]?.Value<long?>();
        var next = (total.HasValue && offset + issues.Count < total.Value) ? (offset + limit).ToString() : null;
        return new PagedResult<Issue>(issues, next);
    }

    public async Task<Issue> GetIssue(string projectId, string issueId, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetConstructionApiUrl(region)}/issues/v1/projects/{NormalizeId(projectId)}/issues/{issueId}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);

        var json = await SendIssuesRequestAsync(request);
        return MapIssue(json);
    }

    public async Task<IEnumerable<IssueType>> GetIssueTypes(string projectId, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetConstructionApiUrl(region)}/issues/v1/projects/{NormalizeId(projectId)}/issue-types?include=subtypes&limit=100";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);

        var json = await SendIssuesRequestAsync(request);
        var types = new List<IssueType>();
        if (json["results"] is JArray results)
        {
            foreach (var item in results)
            {
                if (item is not JObject obj) continue;
                var subtypes = new List<IssueSubtype>();
                if (obj["subtypes"] is JArray subs)
                {
                    foreach (var sub in subs)
                        if (sub is JObject so)
                            subtypes.Add(new IssueSubtype(
                                so["id"]?.Value<string>() ?? "",
                                so["title"]?.Value<string>() ?? ""));
                }
                types.Add(new IssueType(
                    obj["id"]?.Value<string>() ?? "",
                    obj["title"]?.Value<string>() ?? "",
                    subtypes));
            }
        }
        return types;
    }

    public async Task<Issue> CreateIssue(string projectId, string payloadJson, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetConstructionApiUrl(region)}/issues/v1/projects/{NormalizeId(projectId)}/issues";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
        request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

        var json = await SendIssuesRequestAsync(request);
        return MapIssue(json);
    }

    public async Task<Issue> UpdateIssue(string projectId, string issueId, string payloadJson, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetConstructionApiUrl(region)}/issues/v1/projects/{NormalizeId(projectId)}/issues/{issueId}";

        using var request = new HttpRequestMessage(HttpMethod.Patch, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
        request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

        var json = await SendIssuesRequestAsync(request);
        return MapIssue(json);
    }
}
