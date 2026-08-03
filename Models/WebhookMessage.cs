namespace TodoApp.Models;

public class WebhookMessage
{
    public int Id { get; init; }
    public string Sender { get; init; } = "Webhook";
    public string Text { get; init; } = string.Empty;
    public DateTimeOffset ReceivedAt { get; init; } = DateTimeOffset.Now;
}
