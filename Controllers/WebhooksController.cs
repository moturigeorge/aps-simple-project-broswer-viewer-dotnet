using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController : ControllerBase
{
    private readonly APS _aps;
    private readonly IWebhookEventService _eventService;

    public WebhooksController(APS aps, IWebhookEventService eventService)
    {
        _aps = aps;
        _eventService = eventService;
    }

    private static OssRegion ParseRegion(string region)
    {
        return Enum.TryParse<OssRegion>(region, true, out var parsed) ? parsed : OssRegion.US;
    }

    private string ResolveCallbackUrl()
    {
        // A public HTTPS URL is required. Behind a tunnel, set APS_WEBHOOK_CALLBACK_URL
        // to the public base (e.g. https://abc123.ngrok.app); otherwise fall back to the
        // request's own host (only reachable by APS if that host is already public).
        var configured = Environment.GetEnvironmentVariable("APS_WEBHOOK_CALLBACK_URL");
        if (!string.IsNullOrWhiteSpace(configured))
            return $"{configured.TrimEnd('/')}/api/webhooks/issues";
        return $"{Request.Scheme}://{Request.Host}/api/webhooks/issues";
    }

    /// <summary>
    /// Callback endpoint APS invokes when an issue is created or updated.
    /// Persists every received event to the log file.
    /// </summary>
    [HttpPost("issues")]
    public async Task<IActionResult> ReceiveIssueEvent()
    {
        string payload;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
        {
            payload = await reader.ReadToEndAsync();
        }

        // Signature verification is optional: only enforced when a real secret is
        // configured AND APS sent a signature. Otherwise accept so events aren't dropped.
        var signature = Request.Headers["x-adsk-signature"].ToString();
        if (string.IsNullOrEmpty(signature))
            signature = Request.Headers["X-Autodesk-Signature"].ToString();

        var secret = _aps.GetWebhookSecret();
        if (!string.IsNullOrEmpty(signature) && secret != "default-secret")
        {
            if (!_aps.VerifyWebhookSignature(payload, signature))
                return Unauthorized(new { error = "Invalid webhook signature" });
        }

        var eventType = "unknown";
        var sourceId = "unknown";
        try
        {
            var json = JObject.Parse(payload);
            eventType = json["hook"]?["event"]?.Value<string>()
                        ?? json["event"]?.Value<string>()
                        ?? "unknown";
            sourceId = json["payload"]?["project"]?.Value<string>()
                       ?? json["resourceUrn"]?.Value<string>()
                       ?? json["hook"]?["hookId"]?.Value<string>()
                       ?? "unknown";
        }
        catch
        {
            // Non-JSON or validation ping — still record the raw payload.
        }

        await _eventService.LogEventAsync(eventType, payload, sourceId);

        // APS expects a prompt 2xx or it retries and can deactivate the hook.
        return Ok(new { status = "received", eventType });
    }

    /// <summary>Register issue.created + issue.updated hooks for a project.</summary>
    public class RegisterHookForm
    {
        public string ProjectId { get; set; }
    }

    [HttpPost("hooks")]
    public async Task<IActionResult> RegisterHooks([FromBody] RegisterHookForm form, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        if (form == null || string.IsNullOrWhiteSpace(form.ProjectId))
            return BadRequest(new { error = "projectId is required" });

        var callbackUrl = ResolveCallbackUrl();
        if (!callbackUrl.StartsWith("https://"))
            return BadRequest(new { error = $"Callback URL must be public HTTPS. Got '{callbackUrl}'. Set APS_WEBHOOK_CALLBACK_URL to your tunnel URL." });

        try
        {
            var created = new List<object>();
            foreach (var ev in APS.IssuesWebhookEvents)
            {
                var hookId = await _aps.CreateHook(ev, callbackUrl, form.ProjectId, tokens.InternalToken, ParseRegion(region));
                created.Add(new { @event = ev, hookId });
            }
            return Ok(new { callbackUrl, hooks = created });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("hooks")]
    public async Task<IActionResult> ListHooks([FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var hooks = await _aps.ListHooks(tokens.InternalToken, ParseRegion(region));
            return Ok(hooks);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("hooks/{eventName}/{hookId}")]
    public async Task<IActionResult> DeleteHook(string eventName, string hookId, [FromQuery] string region = "US")
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            await _aps.DeleteHook(eventName, hookId, tokens.InternalToken, ParseRegion(region));
            return Ok(new { status = "deleted", eventName, hookId });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Get logged webhook events (most recent last).</summary>
    [HttpGet("events")]
    public async Task<IActionResult> GetEvents([FromQuery] int? limit = null)
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var events = await _eventService.GetEventsAsync(limit);
            return Content(events, "application/json");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Error retrieving events", details = ex.Message });
        }
    }

    [HttpDelete("events")]
    public async Task<IActionResult> ClearEvents()
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var logPath = _aps.GetWebhookEventLogPath();
            if (System.IO.File.Exists(logPath))
                await Task.Run(() => System.IO.File.Delete(logPath));

            return Ok(new { status = "events cleared" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Error clearing events", details = ex.Message });
        }
    }

    [HttpGet("config")]
    public async Task<IActionResult> GetWebhookConfig()
    {
        var tokens = await AuthController.PrepareTokens(Request, Response, _aps);
        if (tokens == null)
            return Unauthorized();

        try
        {
            var logPath = _aps.GetWebhookEventLogPath();
            var logExists = System.IO.File.Exists(logPath);

            return Ok(new
            {
                callbackUrl = ResolveCallbackUrl(),
                system = APS.IssuesWebhookSystem,
                events = APS.IssuesWebhookEvents,
                logPath,
                logExists,
                eventsLogged = logExists ? (await System.IO.File.ReadAllLinesAsync(logPath)).Length : 0
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Error retrieving config", details = ex.Message });
        }
    }
}
