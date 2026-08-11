using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

public class WebhookEventFileService : IWebhookEventService
{
    private readonly APS _aps;

    public WebhookEventFileService(APS aps)
    {
        _aps = aps;
    }

    public async Task LogEventAsync(string eventType, string payload, string sourceId)
    {
        try
        {
            var logPath = _aps.GetWebhookEventLogPath();

            var logEntry = new
            {
                timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                eventType = eventType,
                sourceId = sourceId,
                payload = payload
            };

            var logLine = Newtonsoft.Json.JsonConvert.SerializeObject(logEntry);

            // Append to file with thread-safe locking
            await Task.Run(() =>
            {
                lock (this)
                {
                    using (var writer = new StreamWriter(logPath, append: true, encoding: Encoding.UTF8))
                    {
                        writer.WriteLine(logLine);
                    }
                }
            });
        }
        catch (Exception ex)
        {
            // Log error but don't throw - webhook processing should continue
            Console.Error.WriteLine($"Error logging webhook event: {ex.Message}");
        }
    }

    public async Task<string> GetEventsAsync(int? limit = null)
    {
        try
        {
            var logPath = _aps.GetWebhookEventLogPath();

            if (!File.Exists(logPath))
            {
                return "[]";
            }

            return await Task.Run(() =>
            {
                using (var reader = new StreamReader(logPath, Encoding.UTF8))
                {
                    var lines = reader.ReadToEnd();
                    var allLines = lines.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);

                    var count = limit ?? allLines.Length;
                    var take = Math.Min(count, allLines.Length);
                    var events = allLines[^take..]; // Take last N events

                    var jsonArray = new JArray();
                    foreach (var line in events)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            try
                            {
                                jsonArray.Add(JObject.Parse(line));
                            }
                            catch
                            {
                                // Skip malformed lines
                            }
                        }
                    }

                    return jsonArray.ToString();
                }
            });
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error reading webhook events: {ex.Message}");
            return "[]";
        }
    }
}
