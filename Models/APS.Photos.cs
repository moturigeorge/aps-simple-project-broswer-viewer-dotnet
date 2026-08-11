#nullable enable
using System.Threading.Tasks;

public partial class APS
{
    // ACC Photos API — filter endpoint; an empty filter returns all media.
    public async Task<string> GetPhotos(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/photos/v1/projects/{NormalizeId(projectId)}/photos:filter?limit={limit}&offset={offset}";
        return WrapPage(await PostJsonAsync(url, "{}", internalToken), offset, limit);
    }
}
