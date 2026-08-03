using System.Text.Json;
using TodoApp.Components;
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

    var (sender, text) = ParseWebhookPayload(body);
    var message = inbox.Add(sender, text);

    return Results.Ok(new { status = "received", id = message.Id });
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static (string Sender, string Text) ParseWebhookPayload(string body)
{
    if (string.IsNullOrWhiteSpace(body))
    {
        return ("Webhook", "(üres payload)");
    }

    try
    {
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            var sender = FindStringProperty(doc.RootElement, "sender", "from", "user", "name");
            var text = FindStringProperty(doc.RootElement, "message", "text", "content");

            if (text is not null)
            {
                return (sender ?? "Webhook", text);
            }
        }

        return ("Webhook", JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = true }));
    }
    catch (JsonException)
    {
        return ("Webhook", body);
    }
}

static string? FindStringProperty(JsonElement obj, params string[] propertyNames)
{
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
