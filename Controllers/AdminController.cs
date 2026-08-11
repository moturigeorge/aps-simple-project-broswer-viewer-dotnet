using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly APS _aps;

    public AdminController(APS aps)
    {
        _aps = aps;
    }

    private static OssRegion ParseRegion(string region)
    {
        return Enum.TryParse<OssRegion>(region, true, out var parsed) ? parsed : OssRegion.US;
    }

    [HttpGet("projects/{projectId}/users")]
    public async Task<IActionResult> GetUsers(string projectId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.GetProjectUsers(projectId, tokens.InternalToken, ParseRegion(region), cursor ?? 0, limit);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("projects/{projectId}/users/{userId}")]
    public async Task<IActionResult> GetUser(string projectId, string userId, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.GetProjectUser(projectId, userId, tokens.InternalToken, ParseRegion(region));
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("projects/{projectId}/users")]
    public async Task<IActionResult> AddUser(string projectId, [FromBody] JsonElement body, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.CreateProjectUser(projectId, body.GetRawText(), tokens.InternalToken, ParseRegion(region));
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
