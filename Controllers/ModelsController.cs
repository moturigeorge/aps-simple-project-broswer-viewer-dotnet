using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class ModelsController : ControllerBase
{
    public record BucketObject(string name, string urn);

    private readonly APS _aps;

    public ModelsController(APS aps)
    {
        _aps = aps;
    }

    [HttpGet()]
    public async Task<IActionResult> GetModels()
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
        {
            return Unauthorized();
        }

        try
        {
            // OSS + Model Derivative operate on app-owned resources → 2-legged token.
            var appToken = await _aps.GetAppToken();
            var objects = await _aps.GetObjects(appToken);
            return Ok(from o in objects
                      select new BucketObject(o.ObjectKey, APS.Base64Encode(o.ObjectId)));
        }
        catch (HttpRequestException ex) when (ex.Message.Contains("404"))
        {
            // Bucket doesn't exist yet - return empty list
            return Ok(new List<BucketObject>());
        }
    }

    [HttpGet("{urn}/status")]
    public async Task<IActionResult> GetModelStatus(string urn)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
        {
            return Unauthorized();
        }

        try
        {
            var appToken = await _aps.GetAppToken();
            var status = await _aps.GetTranslationStatus(urn, appToken);
            return Ok(status);
        }
        catch (HttpRequestException ex)
        {
            if (ex.Message.Contains("404") || ex.Message.Contains("400"))
                return Ok(new TranslationStatus("n/a", "", new List<string>()));
            else
                throw;
        }
    }

    [HttpPost("{urn}/translate")]
    public async Task<IActionResult> Translate(string urn)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            string decoded = "";
            try { decoded = APS.Base64Decode(urn); } catch { /* ignore */ }

            // OSS objects are app-owned (2-legged); DM versions are user-scoped (3-legged).
            var isOss = decoded.Contains("os.object:");
            var token = isOss ? await _aps.GetAppToken() : tokens.InternalToken;

            var job = await _aps.TranslateEncoded(urn, null, token);
            return Ok(new { urn = job.Urn });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public class UploadModelForm
    {
        [FromForm(Name = "model-zip-entrypoint")]
        public string Entrypoint { get; set; }

        [FromForm(Name = "model-file")]
        public IFormFile File { get; set; }
    }

    [HttpPost(), DisableRequestSizeLimit]
    public async Task<IActionResult> UploadAndTranslateModel([FromForm] UploadModelForm form)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
        {
            return Unauthorized();
        }

        try
        {
            var appToken = await _aps.GetAppToken();
            using (var stream = new MemoryStream())
            {
                await form.File.CopyToAsync(stream);
                stream.Position = 0;
                var obj = await _aps.UploadModel(form.File.FileName, stream, appToken);
                var job = await _aps.TranslateModel(obj.ObjectId, form.Entrypoint, appToken);
                return Ok(new BucketObject(obj.ObjectKey, job.Urn));
            }
        }
        catch (System.Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    // Download endpoints temporarily disabled - will be re-enabled after token-based migration
    // [HttpGet("{objectId}/download")]
    // [HttpGet("{objectId}/download-direct")]
    // [HttpGet("{objectId}/download-range")]
}
