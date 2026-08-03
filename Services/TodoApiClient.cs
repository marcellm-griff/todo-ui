using System.Net.Http.Json;
using TodoApp.Models;

namespace TodoApp.Services;

public class TodoApiClient(HttpClient httpClient)
{
    public string BaseUrl => httpClient.BaseAddress?.ToString() ?? "(not configured)";

    public async Task<List<TodoItem>> GetTodosAsync(CancellationToken ct = default)
    {
        var result = await httpClient.GetFromJsonAsync<List<TodoItem>>("api/todos", ct);
        return result ?? [];
    }

    public async Task<TodoItem?> CreateTodoAsync(string title, CancellationToken ct = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/todos", new CreateTodoRequest { Title = title, IsDone = false }, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TodoItem>(cancellationToken: ct);
    }

    public async Task SetDoneAsync(int id, string title, bool isDone, CancellationToken ct = default)
    {
        var response = await httpClient.PutAsJsonAsync($"api/todos/{id}", new CreateTodoRequest { Title = title, IsDone = isDone }, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteTodoAsync(int id, CancellationToken ct = default)
    {
        var response = await httpClient.DeleteAsync($"api/todos/{id}", ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<bool> CheckHealthAsync(CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            var response = await httpClient.GetAsync("health", cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
