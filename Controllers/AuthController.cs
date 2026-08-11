using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly APS _aps;

    public AuthController(APS aps)
    {
        _aps = aps;
    }

    public static async Task<Tokens> PrepareTokens(HttpRequest request, HttpResponse response, APS aps)
    {
        if (!request.Cookies.ContainsKey("internal_token"))
        {
            return null;
        }
        var tokens = new Tokens
        {
            PublicToken = request.Cookies["public_token"],
            InternalToken = request.Cookies["internal_token"],
            RefreshToken = request.Cookies["refresh_token"],
            ExpiresAt = DateTime.Parse(request.Cookies["expires_at"], null, System.Globalization.DateTimeStyles.RoundtripKind)
        };

        // Only refresh if token is expired (with 5 minute buffer)
        var refreshBuffer = DateTime.UtcNow.AddSeconds(300);
        if (tokens.ExpiresAt < refreshBuffer)
        {
            try
            {
                tokens = await aps.RefreshTokens(tokens);
                response.Cookies.Append("public_token", tokens.PublicToken);
                response.Cookies.Append("internal_token", tokens.InternalToken);
                response.Cookies.Append("refresh_token", tokens.RefreshToken);
                response.Cookies.Append("expires_at", tokens.ExpiresAt.ToString("o"));
            }
            catch (Exception ex)
            {
                // If refresh fails, return tokens as-is and let endpoint handle
                Console.Error.WriteLine($"Token refresh failed: {ex.Message}");
            }
        }
        return tokens;
    }

    [HttpGet("login")]
    public ActionResult Login()
    {
        var redirectUri = _aps.GetAuthorizationURL();
        return Redirect(redirectUri);
    }

    [HttpGet("debug")]
    public ActionResult DebugCookies()
    {
        var hasCookies = Request.Cookies.ContainsKey("internal_token");
        if (!hasCookies)
        {
            return Ok(new { status = "not_logged_in", message = "No auth cookies found" });
        }

        try
        {
            var expiresAtStr = Request.Cookies["expires_at"];
            var expiresAt = DateTime.Parse(expiresAtStr, null, System.Globalization.DateTimeStyles.RoundtripKind);
            var now = DateTime.UtcNow;
            var timeUntilExpiry = (expiresAt - now).TotalSeconds;

            return Ok(new
            {
                status = "logged_in",
                token_set = true,
                expires_at = expiresAtStr,
                now = now.ToString("o"),
                seconds_until_expiry = timeUntilExpiry,
                is_expired = timeUntilExpiry < 0,
                needs_refresh = timeUntilExpiry < 300
            });
        }
        catch (Exception ex)
        {
            return Ok(new { status = "error", message = ex.Message });
        }
    }

    [HttpGet("logout")]
    public ActionResult Logout()
    {
        Response.Cookies.Delete("public_token");
        Response.Cookies.Delete("internal_token");
        Response.Cookies.Delete("refresh_token");
        Response.Cookies.Delete("expires_at");
        return Redirect("/");
    }

    [HttpGet("callback")]
    public async Task<ActionResult> Callback(string code)
    {
        var tokens = await _aps.GenerateTokens(code);
        Response.Cookies.Append("public_token", tokens.PublicToken);
        Response.Cookies.Append("internal_token", tokens.InternalToken);
        Response.Cookies.Append("refresh_token", tokens.RefreshToken);
        Response.Cookies.Append("expires_at", tokens.ExpiresAt.ToString("o"));
        return Redirect("/");
    }

    [HttpGet("profile")]
    public async Task<ActionResult> GetProfile()
    {
        var tokens = await PrepareTokens(Request, Response, _aps);
        if (tokens == null)
        {
            return Unauthorized();
        }
        var profile = await _aps.GetUserProfile(tokens);
        return Ok(new { name = profile.Name });
    }

    [HttpGet("token")]
    public async Task<ActionResult> GetPublicToken()
    {
        var tokens = await PrepareTokens(Request, Response, _aps);
        if (tokens == null)
        {
            return Unauthorized();
        }
        var expiresIn = Math.Floor((tokens.ExpiresAt - DateTime.UtcNow).TotalSeconds);
        return Ok(new { access_token = tokens.PublicToken, expires_in = expiresIn });
    }
}
