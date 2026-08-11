#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public record Job(string Urn, string Request);
public record TranslationStatus(string Status, string Progress, IEnumerable<string>? Messages);

public partial class APS
{
    private void InitializeDerivatives()
    {
        // HTTP client will be used for derivative API calls
    }

    public static string Base64Encode(string plainText)
    {
        var plainTextBytes = System.Text.Encoding.UTF8.GetBytes(plainText);
        return System.Convert.ToBase64String(plainTextBytes)
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    // Decodes a URL-safe base64 URN back to its plain string (e.g. to inspect
    // whether it's an OSS object or a Data Management version URN).
    public static string Base64Decode(string urlSafe)
    {
        if (string.IsNullOrEmpty(urlSafe)) return "";
        var s = urlSafe.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; }
        return System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(s));
    }

    public Task<Job> TranslateModel(string objectId, string rootFilename, string internalToken)
        => TranslateModel(objectId, rootFilename, internalToken, _defaultRegion);

    public Task<Job> TranslateModel(string objectId, string rootFilename, string internalToken, OssRegion region)
        => TranslateEncoded(Base64Encode(objectId), rootFilename, internalToken, region);

    // Starts a Model Derivative translation job. `encodedUrn` is the (URL-safe) base64
    // URN of the source — an OSS objectId or a DM version URN. x-ads-force re-runs even
    // if a (possibly failed) manifest already exists.
    public async Task<Job> TranslateEncoded(string encodedUrn, string rootFilename, string internalToken, OssRegion region = OssRegion.US)
    {
        var derivUrl = GetDerivApiUrl(region);
        var url = $"{derivUrl}/designdata/job";
        var regionStr = region == OssRegion.EU ? "EMEA" : (region == OssRegion.APAC ? "APAC" : "US");

        var input = new JObject { ["urn"] = encodedUrn };
        if (!string.IsNullOrEmpty(rootFilename))
        {
            input["compressedUrn"] = true;
            input["rootFilename"] = rootFilename;
        }
        var payload = new JObject
        {
            ["input"] = input,
            ["output"] = new JObject
            {
                ["destination"] = new JObject { ["region"] = regionStr },
                ["formats"] = new JArray { new JObject { ["type"] = "svf", ["views"] = new JArray { "2d", "3d" } } }
            }
        };

        using (var request = new HttpRequestMessage(HttpMethod.Post, url))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
            request.Headers.TryAddWithoutValidation("x-ads-force", "true");
            request.Content = new StringContent(payload.ToString(), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new Exception($"{(int)response.StatusCode} {response.ReasonPhrase}: {responseContent}");

            var json = JObject.Parse(responseContent);
            return new Job(
                json["urn"]?.Value<string>() ?? "",
                json["result"]?.Value<string>() ?? json["request"]?.Value<string>() ?? ""
            );
        }
    }

    public async Task<TranslationStatus> GetTranslationStatus(string urn, string internalToken)
    {
        return await GetTranslationStatus(urn, internalToken, _defaultRegion);
    }

    public async Task<TranslationStatus> GetTranslationStatus(string urn, string internalToken, OssRegion region)
    {
        try
        {
            var derivUrl = GetDerivApiUrl(region);
            var url = $"{derivUrl}/designdata/{urn}/manifest";

            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", internalToken);
                var response = await _httpClient.SendAsync(request);

                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    return new TranslationStatus("n/a", "", new List<string>());

                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(responseContent);

                var status = json["status"]?.Value<string>() ?? "unknown";
                var progress = json["progress"]?.Value<string>() ?? "";

                var messages = new List<string>();
                var derivatives = json["derivatives"] as JArray;
                if (derivatives != null)
                {
                    foreach (var deriv in derivatives)
                    {
                        var msgs = deriv["messages"] as JArray;
                        if (msgs != null)
                        {
                            foreach (var msg in msgs)
                            {
                                if (msg["type"]?.Value<string>() == "error")
                                {
                                    messages.Add(msg["message"]?.Value<string>() ?? "");
                                }
                            }
                        }
                    }
                }

                return new TranslationStatus(status, progress, messages);
            }
        }
        catch (Exception ex)
        {
            if (ex.Message.Contains("404"))
                return new TranslationStatus("n/a", "", new List<string>());
            throw;
        }
    }
}
