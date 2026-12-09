using System.Text.Json;
using Microsoft.JSInterop;

namespace Client.Services;

public sealed class SyntaxApiBridge(SyntaxApiClient apiClient)
{
    private readonly SyntaxApiClient _apiClient = apiClient;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [JSInvokable]
    public async Task<string> CallAsync(string method, string payloadJson)
    {
        using var payload = JsonDocument.Parse(string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson);
        var root = payload.RootElement;
        object? result = method switch
        {
            "api.info" => new { baseAddress = _apiClient.BaseAddress },
            "files.list" => await _apiClient.ListFilesAsync(GetString(root, "path", "/")),
            "files.cd" => await _apiClient.ChangeDirectoryAsync(GetString(root, "path", "/")),
            "files.search" => await _apiClient.SearchFilesAsync(
                GetString(root, "path", "/"),
                GetString(root, "query", ""),
                GetStringArray(root, "tags")),
            "files.upload" => await _apiClient.UploadFileAsync(
                GetString(root, "name", ""),
                GetString(root, "path", "/"),
                GetStringArray(root, "tags"),
                Convert.FromBase64String(GetString(root, "contentBase64", ""))),
            "files.download" => await _apiClient.DownloadFileAsync(GetInt(root, "id")),
            "files.delete" => await DeleteFileAsync(GetInt(root, "id")),
            "files.tags" => await UpdateFileTagsAsync(GetInt(root, "id"), GetStringArray(root, "tags")),
            "files.link.add" => await AddFileLinkAsync(GetInt(root, "id"), GetInt(root, "linkedId")),
            "files.link.remove" => await RemoveFileLinkAsync(GetInt(root, "id"), GetInt(root, "linkedId")),
            "tags.list" => await _apiClient.ListTagsAsync(),
            "tags.replace" => await ReplaceTagsAsync(GetStringArray(root, "names")),
            "tags.create" => await _apiClient.CreateTagAsync(GetString(root, "name", ""), GetString(root, "color", "#a4511e")),
            "tags.delete" => await DeleteTagAsync(GetString(root, "name", "")),
            "graph.get" => await _apiClient.GetGraphAsync(),
            _ => throw new InvalidOperationException($"Неизвестная операция API: {method}"),
        };

        return JsonSerializer.Serialize(result, JsonOptions);
    }

    private async Task<object> DeleteFileAsync(int id)
    {
        await _apiClient.DeleteFileAsync(id);
        return new { ok = true };
    }

    private async Task<object> DeleteTagAsync(string name)
    {
        await _apiClient.DeleteTagAsync(name);
        return new { ok = true };
    }

    private async Task<object> UpdateFileTagsAsync(int id, string[] tags)
    {
        await _apiClient.UpdateFileTagsAsync(id, tags);
        return new { ok = true };
    }

    private async Task<object> AddFileLinkAsync(int id, int linkedId)
    {
        await _apiClient.AddFileLinkAsync(id, linkedId);
        return new { ok = true };
    }

    private async Task<object> RemoveFileLinkAsync(int id, int linkedId)
    {
        await _apiClient.RemoveFileLinkAsync(id, linkedId);
        return new { ok = true };
    }

    private async Task<object> ReplaceTagsAsync(string[] names)
    {
        await _apiClient.ReplaceTagsAsync(names);
        return new { ok = true };
    }

    private static string GetString(JsonElement root, string name, string fallback) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? fallback
            : fallback;

    private static int GetInt(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.TryGetInt32(out var result)
            ? result
            : throw new ArgumentException($"Параметр {name} обязателен.");

    private static string[] GetStringArray(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!).ToArray()
            : [];

}
