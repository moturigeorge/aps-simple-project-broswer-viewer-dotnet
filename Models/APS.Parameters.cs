#nullable enable
using System.Threading.Tasks;

public partial class APS
{
    // Autodesk Parameters API — account-level parameter groups/collections/parameters.
    // accountId is the hub GUID (with the "b." prefix removed).
    public async Task<string> GetParameterGroups(string accountId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetParametersApiUrl(region)}/accounts/{NormalizeId(accountId)}/groups?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }

    public async Task<string> GetParameterCollections(string accountId, string groupId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetParametersApiUrl(region)}/accounts/{NormalizeId(accountId)}/groups/{groupId}/collections?limit={limit}&offset={offset}";
        var json = await GetJsonAsync(url, internalToken);
        return WrapPage(json, offset, limit);
    }

    public async Task<string> GetParameters(string accountId, string groupId, string collectionId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetParametersApiUrl(region)}/accounts/{NormalizeId(accountId)}/groups/{groupId}/collections/{collectionId}/parameters?limit={limit}&offset={offset}";
        var json = await GetJsonAsync(url, internalToken);
        return WrapPage(json, offset, limit);
    }

    public async Task<string> SearchParameters(string accountId, string groupId, string collectionId, string searchJson, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetParametersApiUrl(region)}/accounts/{NormalizeId(accountId)}/groups/{groupId}/collections/{collectionId}/parameters:search";
        return await PostJsonAsync(url, searchJson, internalToken);
    }
}
