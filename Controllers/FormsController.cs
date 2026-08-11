using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class FormsController : ControllerBase
{
    private readonly APS _aps;

    public FormsController(APS aps)
    {
        _aps = aps;
    }

    private static OssRegion ParseRegion(string region)
    {
        return Enum.TryParse<OssRegion>(region, true, out var parsed) ? parsed : OssRegion.US;
    }

    [HttpGet("projects/{projectId}")]
    public async Task<IActionResult> GetForms(string projectId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.GetForms(projectId, tokens.InternalToken, ParseRegion(region), cursor ?? 0, limit);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("projects/{projectId}/form-templates")]
    public async Task<IActionResult> GetFormTemplates(string projectId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var json = await _aps.GetFormTemplates(projectId, tokens.InternalToken, ParseRegion(region), cursor ?? 0, limit);
            return Content(json, "application/json");
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
