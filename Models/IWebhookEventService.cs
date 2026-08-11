using System.Threading.Tasks;

public interface IWebhookEventService
{
    Task LogEventAsync(string eventType, string payload, string sourceId);
    Task<string> GetEventsAsync(int? limit = null);
}
