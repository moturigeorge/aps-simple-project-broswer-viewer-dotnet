using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class DataManagementController : ControllerBase
{
    private readonly APS _aps;

    public DataManagementController(APS aps)
    {
        _aps = aps;
    }

    [HttpGet("hubs")]
    public async Task<IActionResult> GetHubs([FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        var hubs = await _aps.GetHubs(tokens.InternalToken, parsedRegion);
        return Ok(hubs.Select(h => new
        {
            id = h.Id,
            name = h.Name,
            region = h.Region
        }));
    }

    [HttpGet("hubs/{hubId}/projects")]
    public async Task<IActionResult> GetProjects(string hubId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        try
        {
            var page = await _aps.GetProjects(hubId, tokens.InternalToken, parsedRegion, cursor ?? 0, limit);
            return Ok(new
            {
                items = page.Items.Select(p => new { id = p.Id, name = p.Name, hubId = p.HubId }),
                next = page.Next
            });
        }
        catch (System.Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("hubs/{hubId}/projects/{projectId}/folders")]
    public async Task<IActionResult> GetFolders(string hubId, string projectId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        try
        {
            var page = await _aps.GetFolders(hubId, projectId, tokens.InternalToken, parsedRegion, cursor ?? 0, limit);
            return Ok(new
            {
                items = page.Items.Select(f => new { id = f.Id, name = f.Name, projectId = f.ProjectId }),
                next = page.Next
            });
        }
        catch (System.Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("folders/{folderId}/subfolders")]
    public async Task<IActionResult> GetSubFolders(string folderId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        try
        {
            var page = await _aps.GetSubFolders(folderId, tokens.InternalToken, parsedRegion, cursor ?? 0, limit);
            return Ok(new
            {
                items = page.Items.Select(f => new { id = f.Id, name = f.Name, projectId = f.ProjectId }),
                next = page.Next
            });
        }
        catch (System.Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("projects/{projectId}/folders/{folderId}/contents")]
    public async Task<IActionResult> GetFolderContents(string projectId, string folderId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        try
        {
            var page = await _aps.GetFolderContents(projectId, folderId, tokens.InternalToken, parsedRegion, cursor ?? 0, limit);
            return Ok(new
            {
                items = page.Items.Select(i => new { id = i.Id, name = i.Name, type = i.Type, projectId = i.ProjectId, folderId = i.FolderId }),
                next = page.Next
            });
        }
        catch (System.Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("projects/{projectId}/items/{itemId}/versions")]
    public async Task<IActionResult> GetItemVersions(string projectId, string itemId, [FromQuery] string region = "US", [FromQuery] int? cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        try
        {
            var page = await _aps.GetItemVersions(projectId, itemId, tokens.InternalToken, parsedRegion, cursor ?? 0, limit);
            return Ok(new
            {
                items = page.Items.Select(v => new { id = v.Id, itemId = v.ItemId, storageId = v.StorageId, createdTime = v.CreatedTime }),
                next = page.Next
            });
        }
        catch (System.Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public class UploadDmFileForm
    {
        [FromForm(Name = "file")]
        public IFormFile File { get; set; }

        [FromForm(Name = "name")]
        public string ItemName { get; set; }
    }

    [HttpPost("projects/{projectId}/folders/{folderId}/upload"), DisableRequestSizeLimit]
    public async Task<IActionResult> UploadAndTranslateToFolder(string projectId, string folderId, [FromForm] UploadDmFileForm form, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (form?.File == null)
            return BadRequest(new { error = "file is required" });

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        try
        {
            var itemName = form.ItemName?.Trim() ?? form.File.FileName;

            using (var stream = new MemoryStream())
            {
                await form.File.CopyToAsync(stream);
                stream.Position = 0;

                var item = await _aps.CreateItem(projectId, folderId, itemName, tokens.InternalToken, parsedRegion);
                var version = await _aps.CreateVersion(projectId, item.Id, stream, form.File.FileName, tokens.InternalToken, parsedRegion);
                var job = await _aps.TranslateEncoded(APS.Base64Encode(version.StorageId), form.File.FileName, tokens.InternalToken, parsedRegion);

                return Ok(new { itemId = item.Id, versionId = version.Id, urn = job.Urn });
            }
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public class CreateFolderRequest
    {
        public string Name { get; set; }
    }

    [HttpPost("projects/{projectId}/folders/{folderId}/subfolder")]
    public async Task<IActionResult> CreateSubfolder(string projectId, string folderId, [FromBody] CreateFolderRequest request, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request?.Name))
            return BadRequest(new { error = "name is required" });

        if (!System.Enum.TryParse<OssRegion>(region, true, out var parsedRegion))
            parsedRegion = OssRegion.US;

        try
        {
            var folder = await _aps.CreateFolder(projectId, folderId, request.Name, tokens.InternalToken, parsedRegion);
            return Ok(new { id = folder.Id, name = folder.Name, projectId = folder.ProjectId });
        }
        catch (System.Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
