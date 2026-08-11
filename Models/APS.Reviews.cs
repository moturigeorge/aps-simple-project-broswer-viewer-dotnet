#nullable enable
using System.Threading.Tasks;

public partial class APS
{
    // ACC Reviews API — approval workflows.
    public async Task<string> GetReviewWorkflows(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/reviews/v1/projects/{NormalizeId(projectId)}/workflows?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }

    public async Task<string> GetReviews(string projectId, string internalToken, OssRegion region = OssRegion.US, int offset = 0, int limit = 50)
    {
        var url = $"{GetConstructionApiUrl(region)}/reviews/v1/projects/{NormalizeId(projectId)}/reviews?limit={limit}&offset={offset}";
        return WrapPage(await GetJsonAsync(url, internalToken), offset, limit);
    }

    public async Task<string> CreateReview(string projectId, string reviewJson, string internalToken, OssRegion region = OssRegion.US)
    {
        var url = $"{GetConstructionApiUrl(region)}/reviews/v1/projects/{NormalizeId(projectId)}/reviews";
        return await PostJsonAsync(url, reviewJson, internalToken);
    }
}
