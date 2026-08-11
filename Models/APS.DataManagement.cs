#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public record Hub(string Id, string Name, string Region);
public record Project(string Id, string Name, string HubId);
public record Folder(string Id, string Name, string ProjectId);
public record FolderItem(string Id, string Name, string Type, string ProjectId, string FolderId);
public record Version(string Id, string ItemId, string StorageId, string CreatedTime);

public partial class APS
{
    private void InitializeDataManagement()
    {
        // HTTP client will be used for Data Management API calls
    }

    public async Task<IEnumerable<Hub>> GetHubs(string internalToken, OssRegion region = OssRegion.US)
    {
        var dmUrl = GetProjectApiUrl(region);
        var url = $"{dmUrl}/hubs?filter[extension.type]=hubs:autodesk.bim360:Account";

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new List<Hub>();
                }
                response.EnsureSuccessStatusCode();
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var hubs = new List<Hub>();
            var data = json["data"] as JArray;
            if (data != null)
            {
                foreach (var hub in data)
                {
                    var attributes = hub["attributes"] as JObject;
                    if (attributes != null)
                    {
                        hubs.Add(new Hub(
                            hub["id"]?.Value<string>() ?? "",
                            attributes["name"]?.Value<string>() ?? "",
                            attributes["region"]?.Value<string>() ?? ""
                        ));
                    }
                }
            }

            return hubs;
        }
    }

    public async Task<PagedResult<Project>> GetProjects(string hubId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var dmUrl = GetProjectApiUrl(region);
        var pageNumber = limit > 0 ? offset / limit : 0;
        var url = $"{dmUrl}/hubs/{hubId}/projects?page[number]={pageNumber}&page[limit]={limit}";

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new PagedResult<Project>(new List<Project>(), null);
                }
                response.EnsureSuccessStatusCode();
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var projects = new List<Project>();
            var data = json["data"] as JArray;
            if (data != null)
            {
                foreach (var project in data)
                {
                    var attributes = project["attributes"] as JObject;
                    if (attributes != null)
                    {
                        projects.Add(new Project(
                            project["id"]?.Value<string>() ?? "",
                            attributes["name"]?.Value<string>() ?? "",
                            hubId
                        ));
                    }
                }
            }

            var next = (json["links"]?["next"] != null || projects.Count >= limit) ? (offset + limit).ToString() : null;
            return new PagedResult<Project>(projects, next);
        }
    }

    public async Task<PagedResult<Folder>> GetFolders(string hubId, string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var dmUrl = GetProjectApiUrl(region);
        var pageNumber = limit > 0 ? offset / limit : 0;
        var url = $"{dmUrl}/hubs/{hubId}/projects/{projectId}/topFolders?page[number]={pageNumber}&page[limit]={limit}";

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new PagedResult<Folder>(new List<Folder>(), null);
                }
                response.EnsureSuccessStatusCode();
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var folders = new List<Folder>();
            var data = json["data"] as JArray;
            if (data != null)
            {
                foreach (var folder in data)
                {
                    var attributes = folder["attributes"] as JObject;
                    if (attributes != null)
                    {
                        folders.Add(new Folder(
                            folder["id"]?.Value<string>() ?? "",
                            attributes["displayName"]?.Value<string>() ?? "",
                            projectId
                        ));
                    }
                }
            }

            var next = (json["links"]?["next"] != null || folders.Count >= limit) ? (offset + limit).ToString() : null;
            return new PagedResult<Folder>(folders, next);
        }
    }

    public async Task<PagedResult<Folder>> GetSubFolders(string folderId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var dmUrl = GetDataMgmtApiUrl(region);
        var pageNumber = limit > 0 ? offset / limit : 0;
        var url = $"{dmUrl}/folders/{folderId}/contents?page[number]={pageNumber}&page[limit]={limit}";

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new PagedResult<Folder>(new List<Folder>(), null);
                }
                response.EnsureSuccessStatusCode();
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var folders = new List<Folder>();
            var data = json["data"] as JArray;
            if (data != null)
            {
                foreach (var item in data)
                {
                    var type = item["type"]?.Value<string>();
                    if (type == "folders")
                    {
                        var attributes = item["attributes"] as JObject;
                        var relationships = item["relationships"] as JObject;
                        var projectId = "";

                        if (relationships != null)
                        {
                            var project = relationships["project"]?.ToObject<dynamic>();
                            projectId = project?.data?.id ?? "";
                        }

                        if (attributes != null)
                        {
                            folders.Add(new Folder(
                                item["id"]?.Value<string>() ?? "",
                                attributes["displayName"]?.Value<string>() ?? "",
                                projectId
                            ));
                        }
                    }
                }
            }

            var next = (json["links"]?["next"] != null || folders.Count >= limit) ? (offset + limit).ToString() : null;
            return new PagedResult<Folder>(folders, next);
        }
    }

    public async Task<PagedResult<FolderItem>> GetFolderContents(string projectId, string folderId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var dmUrl = GetDataMgmtApiUrl(region);
        var pageNumber = limit > 0 ? offset / limit : 0;
        var url = $"{dmUrl}/projects/{projectId}/folders/{folderId}/contents?page[number]={pageNumber}&page[limit]={limit}";

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new PagedResult<FolderItem>(new List<FolderItem>(), null);
                }
                response.EnsureSuccessStatusCode();
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var items = new List<FolderItem>();
            var data = json["data"] as JArray;
            if (data != null)
            {
                foreach (var item in data)
                {
                    var type = item["type"]?.Value<string>();
                    if (type == "items" || type == "folders")
                    {
                        var attributes = item["attributes"] as JObject;
                        var relationships = item["relationships"] as JObject;
                        var itemProjectId = "";
                        var fId = "";

                        if (relationships != null)
                        {
                            var project = relationships["project"]?.ToObject<dynamic>();
                            itemProjectId = project?.data?.id ?? "";

                            var folder = relationships["parent"]?.ToObject<dynamic>();
                            fId = folder?.data?.id ?? "";
                        }

                        if (attributes != null)
                        {
                            items.Add(new FolderItem(
                                item["id"]?.Value<string>() ?? "",
                                attributes["displayName"]?.Value<string>() ?? "",
                                type,
                                itemProjectId,
                                fId
                            ));
                        }
                    }
                }
            }

            var next = (json["links"]?["next"] != null || items.Count >= limit) ? (offset + limit).ToString() : null;
            return new PagedResult<FolderItem>(items, next);
        }
    }

    public async Task<PagedResult<Version>> GetItemVersions(string projectId, string itemId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var dmUrl = GetDataMgmtApiUrl(region);
        var pageNumber = limit > 0 ? offset / limit : 0;
        var url = $"{dmUrl}/projects/{projectId}/items/{itemId}/versions?page[number]={pageNumber}&page[limit]={limit}";

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return new PagedResult<Version>(new List<Version>(), null);
                }
                response.EnsureSuccessStatusCode();
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var versions = new List<Version>();
            var data = json["data"] as JArray;
            if (data != null)
            {
                foreach (var version in data)
                {
                    var attributes = version["attributes"] as JObject;
                    var relationships = version["relationships"] as JObject;
                    var storageId = "";

                    if (relationships != null)
                    {
                        var storage = relationships["storage"]?.ToObject<dynamic>();
                        storageId = storage?.data?.id ?? "";
                    }

                    if (attributes != null)
                    {
                        versions.Add(new Version(
                            version["id"]?.Value<string>() ?? "",
                            itemId,
                            storageId,
                            attributes["createTime"]?.Value<string>() ?? ""
                        ));
                    }
                }
            }

            var next = (json["links"]?["next"] != null || versions.Count >= limit) ? (offset + limit).ToString() : null;
            return new PagedResult<Version>(versions, next);
        }
    }

    public async Task<FolderItem> CreateItem(string projectId, string folderId, string itemName, string internalToken, OssRegion region = OssRegion.US)
    {
        var dmUrl = GetDataMgmtApiUrl(region);
        var url = $"{dmUrl}/projects/{projectId}/folders/{folderId}/items";
        var payload = new JObject
        {
            ["jsonapi"] = new JObject { ["version"] = "1.0" },
            ["data"] = new JObject
            {
                ["type"] = "items",
                ["attributes"] = new JObject { ["displayName"] = itemName }
            }
        };
        var json = await PostJsonAsync(url, payload.ToString(), internalToken);
        var jobj = JObject.Parse(json);
        return new FolderItem(
            jobj["data"]?["id"]?.Value<string>() ?? "",
            itemName,
            "items",
            projectId,
            folderId
        );
    }

    public async Task<Version> CreateVersion(string projectId, string itemId, Stream fileContent, string fileName, string internalToken, OssRegion region = OssRegion.US)
    {
        var dmUrl = GetDataMgmtApiUrl(region);
        var url = $"{dmUrl}/projects/{projectId}/items/{itemId}/versions";

        var multipart = new MultipartFormDataContent();
        multipart.Add(new StreamContent(fileContent) { Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream") } }, "file", fileName);

        using (var request = new HttpRequestMessage(HttpMethod.Post, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            request.Content = multipart;
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                throw new Exception($"{(int)response.StatusCode} {response.ReasonPhrase}: {body}");
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            var jobj = JObject.Parse(responseContent);

            var storageId = jobj["data"]?["relationships"]?["storage"]?["data"]?["id"]?.Value<string>() ?? "";
            return new Version(
                jobj["data"]?["id"]?.Value<string>() ?? "",
                itemId,
                storageId,
                jobj["data"]?["attributes"]?["createTime"]?.Value<string>() ?? ""
            );
        }
    }

    public async Task<Folder> CreateFolder(string projectId, string folderId, string folderName, string internalToken, OssRegion region = OssRegion.US)
    {
        var dmUrl = GetDataMgmtApiUrl(region);
        var url = $"{dmUrl}/projects/{projectId}/folders/{folderId}/children";
        var payload = new JObject
        {
            ["jsonapi"] = new JObject { ["version"] = "1.0" },
            ["data"] = new JObject
            {
                ["type"] = "folders",
                ["attributes"] = new JObject { ["displayName"] = folderName }
            }
        };
        var json = await PostJsonAsync(url, payload.ToString(), internalToken);
        var jobj = JObject.Parse(json);
        return new Folder(
            jobj["data"]?["id"]?.Value<string>() ?? "",
            folderName,
            projectId
        );
    }
}
