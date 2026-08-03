namespace TodoApp.Models;

public record WebhookField(string Name, string Value);

public record WebhookMessage
{
    public int Id { get; init; }
    public string Sender { get; init; } = "Webhook";
    public string? Title { get; init; }
    public string? Text { get; init; }
    public IReadOnlyList<WebhookField> Fields { get; init; } = [];
    public string? AccentColor { get; init; }
    public DateTimeOffset ReceivedAt { get; init; } = DateTimeOffset.Now;
}
