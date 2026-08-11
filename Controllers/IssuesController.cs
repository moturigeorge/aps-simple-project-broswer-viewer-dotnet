using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class IssuesController : ControllerBase
{
    private readonly APS _aps;

    public IssuesController(APS aps)
    {
        _aps = aps;
    }

    private static OssRegion ParseRegion(string region)
    {
        return Enum.TryParse<OssRegion>(region, true, out var parsed) ? parsed : OssRegion.US;
    }

    [HttpGet("projects/{projectId}")]
    public async Task<IActionResult> GetIssues(string projectId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var page = await _aps.GetIssues(projectId, tokens.InternalToken, ParseRegion(region), cursor ?? 0, limit);
            return Ok(new { items = page.Items, next = page.Next });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("projects/{projectId}/issue-types")]
    public async Task<IActionResult> GetIssueTypes(string projectId, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var types = await _aps.GetIssueTypes(projectId, tokens.InternalToken, ParseRegion(region));
            return Ok(types);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("projects/{projectId}")]
    public async Task<IActionResult> CreateIssue(string projectId, [FromBody] JsonElement body, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var issue = await _aps.CreateIssue(projectId, body.GetRawText(), tokens.InternalToken, ParseRegion(region));
            return Ok(issue);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("projects/{projectId}/{issueId}")]
    public async Task<IActionResult> UpdateIssue(string projectId, string issueId, [FromBody] JsonElement body, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var issue = await _aps.UpdateIssue(projectId, issueId, body.GetRawText(), tokens.InternalToken, ParseRegion(region));
            return Ok(issue);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
