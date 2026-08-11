using System;
using System.Collections.Generic;

public enum OssRegion
{
    US,
    EU,
    APAC
}

public partial class APS
{
    private readonly OssRegion _defaultRegion;
    private static readonly Dictionary<OssRegion, string> RegionEndpoints = new()
    {
        { OssRegion.US, "https://developer.api.autodesk.com" },
        { OssRegion.EU, "https://developer.eu.api.autodesk.com" },
        { OssRegion.APAC, "https://developer.apac.api.autodesk.com" }
    };

    private string GetOssApiUrl(OssRegion region = OssRegion.US)
    {
        if (!RegionEndpoints.TryGetValue(region, out var baseUrl))
            throw new ArgumentException($"Unsupported region: {region}");
        return $"{baseUrl}/oss/v2/buckets";
    }

    private string GetDerivApiUrl(OssRegion region = OssRegion.US)
    {
        if (!RegionEndpoints.TryGetValue(region, out var baseUrl))
            throw new ArgumentException($"Unsupported region: {region}");
        return $"{baseUrl}/modelderivative/v2";
    }

    private string GetDataMgmtApiUrl(OssRegion region = OssRegion.US)
    {
        if (!RegionEndpoints.TryGetValue(region, out var baseUrl))
            throw new ArgumentException($"Unsupported region: {region}");
        return $"{baseUrl}/data/v1";
    }

    private string GetProjectApiUrl(OssRegion region = OssRegion.US)
    {
        if (!RegionEndpoints.TryGetValue(region, out var baseUrl))
            throw new ArgumentException($"Unsupported region: {region}");
        return $"{baseUrl}/project/v1";
    }

    private string GetConstructionApiUrl(OssRegion region = OssRegion.US)
    {
        if (!RegionEndpoints.TryGetValue(region, out var baseUrl))
            throw new ArgumentException($"Unsupported region: {region}");
        return $"{baseUrl}/construction";
    }

    private string GetWebhooksApiUrl(OssRegion region = OssRegion.US)
    {
        if (!RegionEndpoints.TryGetValue(region, out var baseUrl))
            throw new ArgumentException($"Unsupported region: {region}");
        return $"{baseUrl}/webhooks/v1";
    }

    private string GetParametersApiUrl(OssRegion region = OssRegion.US)
    {
        if (!RegionEndpoints.TryGetValue(region, out var baseUrl))
            throw new ArgumentException($"Unsupported region: {region}");
        return $"{baseUrl}/parameters/v1";
    }

    // ACC/construction APIs expect the raw project/hub GUID, without the
    // "b." prefix that the Data Management API returns.
    public static string NormalizeId(string id)
    {
        if (string.IsNullOrEmpty(id))
            return id;
        return id.StartsWith("b.") ? id.Substring(2) : id;
    }
}
