using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public record ObjectDetails(string ObjectId, string ObjectKey, long ObjectSize);
public record BucketObjects(List<ObjectDetails> Items, string Next);
public record BucketDetails(string BucketKey, long CreatedDate, string PolicyKey);

public partial class APS
{
    private void InitializeOss()
    {
        // Clients will be created on-demand with current token
    }

    private async Task EnsureBucketExists(string bucketKey, string internalToken, OssRegion region = OssRegion.US)
    {
        var ossApiUrl = GetOssApiUrl(region);
        var url = $"{ossApiUrl}/{bucketKey}/details";

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                await CreateBucket(bucketKey, internalToken, region);
            }
            else if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Failed to check bucket: {response.StatusCode}");
            }
        }
    }

    private async Task CreateBucket(string bucketKey, string internalToken, OssRegion region = OssRegion.US)
    {
        var ossApiUrl = GetOssApiUrl(region);
        var url = ossApiUrl;
        var payload = new { bucketKey, policyKey = "temporary" };
        var content = new StringContent(
            Newtonsoft.Json.JsonConvert.SerializeObject(payload),
            System.Text.Encoding.UTF8,
            "application/json"
        );

        using (var request = new HttpRequestMessage(HttpMethod.Post, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            request.Content = content;
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Failed to create bucket: {response.StatusCode}");
            }
        }
    }

    public async Task<ObjectDetails> UploadModel(string objectName, Stream content, string internalToken)
    {
        return await UploadModel(objectName, content, internalToken, _defaultRegion);
    }

    public async Task<ObjectDetails> UploadModel(string objectName, Stream content, string internalToken, OssRegion region)
    {
        await EnsureBucketExists(_bucket, internalToken, region);
        var ossApiUrl = GetOssApiUrl(region);
        var url = $"{ossApiUrl}/{_bucket}/objects/{Uri.EscapeDataString(objectName)}";

        using (var request = new HttpRequestMessage(HttpMethod.Put, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            request.Content = new StreamContent(content);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            return new ObjectDetails(
                json["objectId"]?.Value<string>() ?? "",
                json["objectKey"]?.Value<string>() ?? objectName,
                json["size"]?.Value<long>() ?? 0
            );
        }
    }

    public async Task<IEnumerable<ObjectDetails>> GetObjects(string internalToken)
    {
        return await GetObjects(internalToken, _defaultRegion);
    }

    public async Task<IEnumerable<ObjectDetails>> GetObjects(string internalToken, OssRegion region)
    {
        const int PageSize = 64;
        var ossApiUrl = GetOssApiUrl(region);
        var results = new List<ObjectDetails>();
        string marker = null;

        while (true)
        {
            var url = $"{ossApiUrl}/{_bucket}/objects?limit={PageSize}";
            if (!string.IsNullOrEmpty(marker))
                url += $"&startAt={Uri.EscapeDataString(marker)}";

            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
                var response = await _httpClient.SendAsync(request);
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(responseContent);

                var items = json["items"] as JArray;
                if (items != null)
                {
                    foreach (var item in items)
                    {
                        results.Add(new ObjectDetails(
                            item["objectId"]?.Value<string>() ?? "",
                            item["objectKey"]?.Value<string>() ?? "",
                            item["size"]?.Value<long>() ?? 0
                        ));
                    }
                }

                marker = json["next"]?.Value<string>();
                if (string.IsNullOrEmpty(marker))
                    break;
            }
        }

        return results;
    }

    // --- Multi-bucket operations ------------------------------------------

    // Extracts the `startAt` value from an OSS "next" URL, to use as an opaque cursor.
    private static string ExtractStartAt(string nextUrl)
    {
        if (string.IsNullOrEmpty(nextUrl)) return null;
        var idx = nextUrl.IndexOf("startAt=", StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return null;
        var val = nextUrl.Substring(idx + "startAt=".Length);
        var amp = val.IndexOf('&');
        if (amp >= 0) val = val.Substring(0, amp);
        return Uri.UnescapeDataString(val);
    }

    public async Task<PagedResult<BucketDetails>> ListBuckets(string internalToken, OssRegion region = OssRegion.US, string startAt = null, int limit = 50)
    {
        var ossApiUrl = GetOssApiUrl(region);
        var url = $"{ossApiUrl}?limit={limit}";
        if (!string.IsNullOrEmpty(startAt))
            url += $"&startAt={Uri.EscapeDataString(startAt)}";

        var results = new List<BucketDetails>();
        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var items = json["items"] as JArray;
            if (items != null)
            {
                foreach (var item in items)
                {
                    results.Add(new BucketDetails(
                        item["bucketKey"]?.Value<string>() ?? "",
                        item["createdDate"]?.Value<long>() ?? 0,
                        item["policyKey"]?.Value<string>() ?? ""
                    ));
                }
            }

            return new PagedResult<BucketDetails>(results, ExtractStartAt(json["next"]?.Value<string>()));
        }
    }

    public async Task<BucketDetails> CreateBucket(string bucketKey, string policyKey, string internalToken, OssRegion region = OssRegion.US)
    {
        var ossApiUrl = GetOssApiUrl(region);
        var payload = new { bucketKey, policyKey = string.IsNullOrEmpty(policyKey) ? "temporary" : policyKey };
        var content = new StringContent(
            Newtonsoft.Json.JsonConvert.SerializeObject(payload),
            System.Text.Encoding.UTF8,
            "application/json"
        );

        using (var request = new HttpRequestMessage(HttpMethod.Post, ossApiUrl))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            request.Content = content;
            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            return new BucketDetails(
                json["bucketKey"]?.Value<string>() ?? bucketKey,
                json["createdDate"]?.Value<long>() ?? 0,
                json["policyKey"]?.Value<string>() ?? payload.policyKey
            );
        }
    }

    public async Task DeleteBucket(string bucketKey, string internalToken, OssRegion region = OssRegion.US)
    {
        var ossApiUrl = GetOssApiUrl(region);
        var url = $"{ossApiUrl}/{bucketKey}";

        using (var request = new HttpRequestMessage(HttpMethod.Delete, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();
        }
    }

    public async Task<ObjectDetails> UploadModelToBucket(string bucketKey, string objectName, Stream content, string internalToken, OssRegion region = OssRegion.US)
    {
        var ossApiUrl = GetOssApiUrl(region);
        var url = $"{ossApiUrl}/{bucketKey}/objects/{Uri.EscapeDataString(objectName)}";

        using (var request = new HttpRequestMessage(HttpMethod.Put, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            request.Content = new StreamContent(content);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            return new ObjectDetails(
                json["objectId"]?.Value<string>() ?? "",
                json["objectKey"]?.Value<string>() ?? objectName,
                json["size"]?.Value<long>() ?? 0
            );
        }
    }

    public async Task<PagedResult<ObjectDetails>> GetObjectsInBucket(string bucketKey, string internalToken, OssRegion region = OssRegion.US, string startAt = null, int limit = 50)
    {
        var ossApiUrl = GetOssApiUrl(region);
        var url = $"{ossApiUrl}/{bucketKey}/objects?limit={limit}";
        if (!string.IsNullOrEmpty(startAt))
            url += $"&startAt={Uri.EscapeDataString(startAt)}";

        var results = new List<ObjectDetails>();
        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(responseContent);

            var items = json["items"] as JArray;
            if (items != null)
            {
                foreach (var item in items)
                {
                    results.Add(new ObjectDetails(
                        item["objectId"]?.Value<string>() ?? "",
                        item["objectKey"]?.Value<string>() ?? "",
                        item["size"]?.Value<long>() ?? 0
                    ));
                }
            }

            return new PagedResult<ObjectDetails>(results, ExtractStartAt(json["next"]?.Value<string>()));
        }
    }
}
