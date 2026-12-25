using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;

namespace TaskTracker.Web.Services;

public record LoginResult(string Token, DateTime ExpiresAt, string Username, string Role);
public record ProjectModel(int Id, string Name, string? Description, int TaskCount, int DoneCount);
public record TaskModel(int Id, string Title, string? Description, string Status, DateTime? DueDate);

public class ApiClient
{
    private readonly HttpClient _http;
    private readonly AuthenticationStateProvider _auth;

    public ApiClient(HttpClient http, AuthenticationStateProvider auth)
    {
        _http = http;
        _auth = auth;
    }

    public async Task<LoginResult?> LoginAsync(string username, string password)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", new { username, password });
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LoginResult>();
    }

    public async Task<List<ProjectModel>> GetProjectsAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "api/projects");
        return await response.Content.ReadFromJsonAsync<List<ProjectModel>>() ?? [];
    }

    public async Task<ProjectModel?> GetProjectAsync(int projectId)
    {
        using var response = await SendAsync(HttpMethod.Get, $"api/projects/{projectId}");
        return await response.Content.ReadFromJsonAsync<ProjectModel>();
    }

    public async Task<List<TaskModel>> GetTasksAsync(int projectId)
    {
        using var response = await SendAsync(HttpMethod.Get, $"api/projects/{projectId}/tasks");
        return await response.Content.ReadFromJsonAsync<List<TaskModel>>() ?? [];
    }

    public async Task AddTaskAsync(int projectId, string title, string? description, DateTime? dueDate)
    {
        using var response = await SendAsync(
            HttpMethod.Post, $"api/projects/{projectId}/tasks", new { title, description, dueDate });
    }

    public async Task UpdateTaskStatusAsync(int taskId, string status)
    {
        using var response = await SendAsync(
            HttpMethod.Patch, $"api/tasks/{taskId}/status", new { status });
    }

    public async Task DeleteTaskAsync(int taskId)
    {
        using var response = await SendAsync(HttpMethod.Delete, $"api/tasks/{taskId}");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null)
    {
        var state = await _auth.GetAuthenticationStateAsync();
        var token = state.User.FindFirst("access_token")?.Value;

        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);

        var response = await _http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new UnauthorizedAccessException("Session expired.");

        response.EnsureSuccessStatusCode();
        return response;
    }
}