using TodoApp.Models;

namespace TodoApp.Services;

public class WebhookInbox
{
    private const int MaxMessages = 100;
    private readonly object gate = new();
    private readonly List<WebhookMessage> messages = [];
    private int nextId = 1;

    public event Action<WebhookMessage>? MessageReceived;

    public IReadOnlyList<WebhookMessage> GetMessages()
    {
        lock (gate)
        {
            return messages.ToList();
        }
    }

    public WebhookMessage Add(WebhookMessage draft)
    {
        WebhookMessage message;
        lock (gate)
        {
            message = draft with { Id = nextId++, ReceivedAt = DateTimeOffset.Now };
            messages.Insert(0, message);
            if (messages.Count > MaxMessages)
            {
                messages.RemoveAt(messages.Count - 1);
            }
        }

        MessageReceived?.Invoke(message);
        return message;
    }
}
