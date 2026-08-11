using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class ParametersController : ControllerBase
{
    private readonly APS _aps;

    public ParametersController(APS aps)
    {
        _aps = aps;
    }

    private static OssRegion ParseRegion(string region)
    {
        return Enum.TryParse<OssRegion>(region, true, out var parsed) ? parsed : OssRegion.US;
    }

    [HttpGet("accounts/{accountId}/groups")]
    public async Task<IActionResult> GetGroups(string accountId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.GetParameterGroups(accountId, tokens.InternalToken, ParseRegion(region), cursor ?? 0, limit);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("accounts/{accountId}/groups/{groupId}/collections")]
    public async Task<IActionResult> GetCollections(string accountId, string groupId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.GetParameterCollections(accountId, groupId, tokens.InternalToken, ParseRegion(region), cursor ?? 0, limit);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("accounts/{accountId}/groups/{groupId}/collections/{collectionId}/parameters")]
    public async Task<IActionResult> GetParameters(string accountId, string groupId, string collectionId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.GetParameters(accountId, groupId, collectionId, tokens.InternalToken, ParseRegion(region), cursor ?? 0, limit);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("accounts/{accountId}/groups/{groupId}/collections/{collectionId}/parameters/search")]
    public async Task<IActionResult> SearchParameters(string accountId, string groupId, string collectionId, [FromBody] JsonElement body, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.SearchParameters(accountId, groupId, collectionId, body.GetRawText(), tokens.InternalToken, ParseRegion(region));
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
