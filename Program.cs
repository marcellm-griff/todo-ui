using System.Text.Json;
using TodoApp.Components;
using TodoApp.Models;
using TodoApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<WebhookInbox>();

var apiBaseUrl = builder.Configuration["API_BASE_URL"]
    ?? builder.Configuration["ApiSettings:BaseUrl"]
    ?? "http://localhost:5000";

if (!apiBaseUrl.EndsWith('/'))
{
    apiBaseUrl += "/";
}

builder.Services.AddHttpClient<TodoApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapPost("/webhook", async (HttpRequest request, WebhookInbox inbox) =>
{
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync();

    var draft = ParseWebhookPayload(body);
    var message = inbox.Add(draft);

    return Results.Ok(new { status = "received", id = message.Id });
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static WebhookMessage ParseWebhookPayload(string body)
{
    if (string.IsNullOrWhiteSpace(body))
    {
        return new WebhookMessage { Sender = "Webhook", Text = "(üres payload)" };
    }

    JsonDocument doc;
    try
    {
        doc = JsonDocument.Parse(body);
    }
    catch (JsonException)
    {
        return new WebhookMessage { Sender = "Webhook", Text = body };
    }

    using (doc)
    {
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return new WebhookMessage
            {
                Sender = "Webhook",
                Text = JsonSerializer.Serialize(root, new JsonSerializerOptions { WriteIndented = true }),
            };
        }

        // Coolify notification payload: { success, event, message, project, environment, ... }
        // https://coolify.io/docs/knowledge-base/webhook-payloads
        if (root.TryGetProperty("event", out var eventEl) && eventEl.ValueKind == JsonValueKind.String &&
            root.TryGetProperty("message", out var messageEl) && messageEl.ValueKind == JsonValueKind.String)
        {
            return BuildCoolifyMessage(root, messageEl.GetString()!);
        }

        // Simple { sender, message } shape
        var simpleSender = FindStringProperty(root, "sender", "from", "user", "name");
        var simpleText = FindStringProperty(root, "message", "text", "content");
        if (simpleText is not null)
        {
            return new WebhookMessage { Sender = simpleSender ?? "Webhook", Text = simpleText };
        }

        // Fallback: unrecognized JSON object -> show its top-level properties as fields
        var flatFields = new List<WebhookField>();
        foreach (var prop in root.EnumerateObject())
        {
            var value = prop.Value.ValueKind switch
            {
                JsonValueKind.String => prop.Value.GetString() ?? "",
                JsonValueKind.Null => "null",
                JsonValueKind.True or JsonValueKind.False => prop.Value.GetRawText(),
                _ => prop.Value.GetRawText(),
            };
            flatFields.Add(new WebhookField(prop.Name, value));
        }

        return new WebhookMessage { Sender = "Webhook", Fields = flatFields };
    }
}

static WebhookMessage BuildCoolifyMessage(JsonElement root, string message)
{
    bool? success = root.TryGetProperty("success", out var successEl)
        ? successEl.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => (bool?)null,
        }
        : null;

    var icon = success switch { true => "✅", false => "❌", null => "ℹ️" };
    var accent = success switch { true => "#22c55e", false => "#ef4444", null => "#6366f1" };

    var fields = new List<WebhookField>();
    AddField(fields, root, "project", "Project");
    AddField(fields, root, "environment", "Environment");
    AddField(fields, root, "application_name", "Name");
    AddField(fields, root, "fqdn", "URL");
    AddField(fields, root, "preview_fqdn", "Preview URL");
    AddField(fields, root, "pull_request_id", "PR");
    AddField(fields, root, "deployment_url", "Deployment logs");

    return new WebhookMessage
    {
        Sender = "Coolify",
        Title = $"{icon} {message}",
        Fields = fields,
        AccentColor = accent,
    };
}

static void AddField(List<WebhookField> fields, JsonElement root, string propertyName, string label)
{
    if (!root.TryGetProperty(propertyName, out var el))
    {
        return;
    }

    var value = el.ValueKind switch
    {
        JsonValueKind.String => el.GetString(),
        JsonValueKind.Number => el.GetRawText(),
        _ => null,
    };

    if (!string.IsNullOrWhiteSpace(value))
    {
        fields.Add(new WebhookField(label, value!));
    }
}

static string? FindStringProperty(JsonElement obj, params string[] propertyNames)
{
    if (obj.ValueKind != JsonValueKind.Object)
    {
        return null;
    }

    foreach (var prop in obj.EnumerateObject())
    {
        if (prop.Value.ValueKind == JsonValueKind.String &&
            propertyNames.Any(name => string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return prop.Value.GetString();
        }
    }
    return null;
}
