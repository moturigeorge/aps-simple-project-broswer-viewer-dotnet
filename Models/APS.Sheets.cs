#nullable enable
using System.Threading.Tasks;

public partial class APS
{
    // ACC Sheets API.
    public async Task<string> GetSheets(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/sheets/v1/projects/{NormalizeId(projectId)}/sheets?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }

    public async Task<string> GetVersionSets(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/sheets/v1/projects/{NormalizeId(projectId)}/version-sets?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }
}
