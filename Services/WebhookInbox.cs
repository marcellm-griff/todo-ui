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

    public WebhookMessage Add(string sender, string text)
    {
        WebhookMessage message;
        lock (gate)
        {
            message = new WebhookMessage
            {
                Id = nextId++,
                Sender = string.IsNullOrWhiteSpace(sender) ? "Webhook" : sender,
                Text = text,
                ReceivedAt = DateTimeOffset.Now,
            };
            messages.Add(message);
            if (messages.Count > MaxMessages)
            {
                messages.RemoveAt(0);
            }
        }

        MessageReceived?.Invoke(message);
        return message;
    }
}
