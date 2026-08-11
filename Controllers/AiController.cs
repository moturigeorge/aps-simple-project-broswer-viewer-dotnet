using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;

[ApiController]
[Route("api/[controller]")]
public class AiController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;

    public AiController(IHttpClientFactory httpClientFactory, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
    }

    public class ChatRequest
    {
        public string Message { get; set; }
        public object State { get; set; }
    }

    public class ChatResponse
    {
        public string Response { get; set; }
        public List<object> Actions { get; set; }
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Message))
            return BadRequest(new { error = "message is required" });

        try
        {
            var apiKey = _config["OPENAI_API_KEY"];
            if (string.IsNullOrWhiteSpace(apiKey))
                return BadRequest(new { error = "OpenAI API key not configured" });

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            var stateStr = request.State != null ? System.Text.Json.JsonSerializer.Serialize(request.State) : "{}";

            var payload = new JObject
            {
                ["model"] = "gpt-4o-mini",
                ["temperature"] = 0.7,
                ["messages"] = new JArray
                {
                    new JObject
                    {
                        ["role"] = "system",
                        ["content"] = BuildSystemPrompt()
                    },
                    new JObject
                    {
                        ["role"] = "user",
                        ["content"] = $"Current app state:\n{stateStr}\n\nUser request: {request.Message}"
                    }
                }
            };

            var content = new StringContent(
                payload.ToString(),
                System.Text.Encoding.UTF8,
                "application/json"
            );

            var response = await client.PostAsync(
                "https://api.openai.com/v1/chat/completions",
                content
            );

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return BadRequest(new { error = $"OpenAI API error: {error}" });
            }

            var responseText = await response.Content.ReadAsStringAsync();
            var responseJson = JObject.Parse(responseText);
            var assistantMessage = responseJson["choices"]?[0]?["message"]?["content"]?.Value<string>();

            var actions = ParseActions(assistantMessage);

            return Ok(new ChatResponse
            {
                Response = assistantMessage,
                Actions = actions
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private string BuildSystemPrompt()
    {
        return @"You are a helpful AI assistant for an APS (Autodesk Platform Services) application.

CRITICAL:
- PARAMETERS = Account configuration settings. NOT projects. NOT folders.
- WEBHOOKS = Event notification system. NOT projects.
- BUCKETS = Cloud storage. NOT projects.
- PROJECTS = Lists of projects within a hub.

When user says 'parameters', 'webhooks', or 'buckets', they do NOT want projects.

User requests:
- 'Show parameters' or 'Display parameters' -> User wants PARAMETERS, expand hub then show parameters
- 'Show projects' -> User wants PROJECTS list
- 'Show webhooks' -> User wants WEBHOOKS config
- 'Show buckets' -> User wants BUCKETS list

Actions:
ACTION: {""type"": ""expand_hub"", ""hubName"": ""Hub Name""}
ACTION: {""type"": ""show_parameters""}
ACTION: {""type"": ""show_webhooks""}
ACTION: {""type"": ""show_buckets""}

Always acknowledge accurately what the user asked for.";
    }

    private List<object> ParseActions(string response)
    {
        var actions = new List<object>();
        if (string.IsNullOrEmpty(response)) return actions;

        try
        {
            var lines = response.Split('\n');
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("ACTION:"))
                {
                    var jsonStr = trimmed.Substring(7).Trim();
                    try
                    {
                        var action = JObject.Parse(jsonStr);
                        var dict = action.ToObject<Dictionary<string, object>>();
                        actions.Add(dict);
                    }
                    catch (Exception ex)
                    {
                        System.Console.WriteLine($"Failed to parse action: {ex.Message}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"Error parsing actions: {ex.Message}");
        }
        return actions;
    }
}
