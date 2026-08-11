#nullable enable
using System.Threading.Tasks;

public partial class APS
{
    // ACC Project Admin API — project users.
    public async Task<string> GetProjectUsers(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/admin/v1/projects/{NormalizeId(projectId)}/users?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }

    public Task<string> GetProjectUser(string projectId, string userId, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetConstructionApiUrl(region)}/admin/v1/projects/{NormalizeId(projectId)}/users/{userId}";
        return GetJsonAsync(url, internalToken);
    }

    public Task<string> CreateProjectUser(string projectId, string payloadJson, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetConstructionApiUrl(region)}/admin/v1/projects/{NormalizeId(projectId)}/users";
        return PostJsonAsync(url, payloadJson, internalToken);
    }
}
