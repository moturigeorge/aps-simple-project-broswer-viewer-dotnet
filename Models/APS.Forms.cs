#nullable enable
using System.Threading.Tasks;

public partial class APS
{
    // ACC Forms API.
    public async Task<string> GetForms(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/forms/v1/projects/{NormalizeId(projectId)}/forms?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }

    public async Task<string> GetFormTemplates(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/forms/v1/projects/{NormalizeId(projectId)}/form-templates?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }
}
