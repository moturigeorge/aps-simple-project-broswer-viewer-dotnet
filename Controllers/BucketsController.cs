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
public class BucketsController : ControllerBase
{
    public record BucketInfo(string bucketKey, long createdDate, string policyKey);
    public record BucketObject(string name, string urn);

    private readonly APS _aps;

    public BucketsController(APS aps)
    {
        _aps = aps;
    }

    private static OssRegion ParseRegion(string region)
    {
        return Enum.TryParse<OssRegion>(region, true, out var parsed) ? parsed : OssRegion.US;
    }

    [HttpGet]
    public async Task<IActionResult> ListBuckets([FromQuery] string region = "US", [FromQuery] string cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            // OSS bucket management requires a 2-legged app token.
            var appToken = await _aps.GetAppToken();
            var page = await _aps.ListBuckets(appToken, ParseRegion(region), cursor, limit);
            return Ok(new
            {
                items = page.Items.Select(b => new BucketInfo(b.BucketKey, b.CreatedDate, b.PolicyKey)),
                next = page.Next
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public class CreateBucketForm
    {
        public string BucketKey { get; set; }
        public string PolicyKey { get; set; }
    }

    [HttpPost]
    public async Task<IActionResult> CreateBucket([FromBody] CreateBucketForm form, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (form == null || string.IsNullOrWhiteSpace(form.BucketKey))
            return BadRequest(new { error = "bucketKey is required" });

        try
        {
            var appToken = await _aps.GetAppToken();
            var bucket = await _aps.CreateBucket(form.BucketKey.Trim().ToLower(), form.PolicyKey, appToken, ParseRegion(region));
            return Ok(new BucketInfo(bucket.BucketKey, bucket.CreatedDate, bucket.PolicyKey));
        }
        catch (Exception ex)
        {
            // 409 = bucket key already taken (globally unique), 400 = invalid key
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{bucketKey}")]
    public async Task<IActionResult> DeleteBucket(string bucketKey, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var appToken = await _aps.GetAppToken();
            await _aps.DeleteBucket(bucketKey, appToken, ParseRegion(region));
            return Ok(new { status = "deleted", bucketKey });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{bucketKey}/objects")]
    public async Task<IActionResult> ListObjects(string bucketKey, [FromQuery] string region = "US", [FromQuery] string cursor = null, [FromQuery] int limit = 50)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var appToken = await _aps.GetAppToken();
            var page = await _aps.GetObjectsInBucket(bucketKey, appToken, ParseRegion(region), cursor, limit);
            return Ok(new
            {
                items = page.Items.Select(o => new BucketObject(o.ObjectKey, APS.Base64Encode(o.ObjectId))),
                next = page.Next
            });
        }
        catch (HttpRequestException ex) when (ex.Message.Contains("404"))
        {
            return Ok(new { items = new List<BucketObject>(), next = (string)null });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    public class UploadObjectForm
    {
        [FromForm(Name = "model-zip-entrypoint")]
        public string Entrypoint { get; set; }

        [FromForm(Name = "model-file")]
        public IFormFile File { get; set; }
    }

    [HttpPost("{bucketKey}/objects"), DisableRequestSizeLimit]
    public async Task<IActionResult> UploadAndTranslate(string bucketKey, [FromForm] UploadObjectForm form, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (form?.File == null)
            return BadRequest(new { error = "model-file is required" });

        try
        {
            var parsedRegion = ParseRegion(region);
            var appToken = await _aps.GetAppToken();
            using (var stream = new MemoryStream())
            {
                await form.File.CopyToAsync(stream);
                stream.Position = 0;
                var obj = await _aps.UploadModelToBucket(bucketKey, form.File.FileName, stream, appToken, parsedRegion);
                var job = await _aps.TranslateModel(obj.ObjectId, form.Entrypoint, appToken, parsedRegion);
                return Ok(new BucketObject(obj.ObjectKey, job.Urn));
            }
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
