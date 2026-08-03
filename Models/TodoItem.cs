using System.Text.Json.Serialization;

namespace TodoApp.Models;

public class TodoItem
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("isDone")]
    public bool IsDone { get; set; }
}

public class CreateTodoRequest
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("isDone")]
    public bool IsDone { get; set; }
}
