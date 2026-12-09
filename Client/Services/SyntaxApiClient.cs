using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Client.Services;

public sealed class SyntaxApiClient(HttpClient httpClient)
{
    private readonly HttpClient _httpClient = httpClient;
    public string BaseAddress => _httpClient.BaseAddress?.ToString() ?? string.Empty;

    public Task<List<ApiFile>> ListFilesAsync(string path, CancellationToken cancellationToken = default) =>
        GetAsync<List<ApiFile>>($"api/files/ls?path={Escape(path)}", cancellationToken);

    public Task<JsonElement> ChangeDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
        GetAsync<JsonElement>($"api/files/cd?path={Escape(path)}", cancellationToken);

    public Task<List<ApiFile>> SearchFilesAsync(string path, string query, IReadOnlyList<string> tags, CancellationToken cancellationToken = default)
    {
        var parameters = new List<string> { $"path={Escape(path)}" };
        if (!string.IsNullOrWhiteSpace(query))
            parameters.Add($"nameQuery={Escape(query)}");
        parameters.AddRange(tags.Select(tag => $"tags={Escape(tag)}"));
        return GetAsync<List<ApiFile>>($"api/files/find?{string.Join('&', parameters)}", cancellationToken);
    }

    public async Task UpdateFileTagsAsync(int id, IReadOnlyList<string> tags, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsJsonAsync($"api/files/{id}/tags", tags, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task AddFileLinkAsync(int id, int linkedId, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsync($"api/files/{id}/links/{linkedId}", content: null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task RemoveFileLinkAsync(int id, int linkedId, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync($"api/files/{id}/links/{linkedId}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<List<ApiTag>> ListTagsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<List<ApiTag>>("api/tags", cancellationToken);

    public async Task<ApiTag> CreateTagAsync(string name, string color, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/tags/new", new { name, color }, cancellationToken);
        return await ReadResponseAsync<ApiTag>(response, cancellationToken);
    }

    public async Task ReplaceTagsAsync(IReadOnlyList<string> names, CancellationToken cancellationToken = default)
    {
        var tags = names.Select(name => new ApiTag(0, name, "#fff")).ToArray();
        using var response = await _httpClient.PutAsJsonAsync("api/tags", tags, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeleteTagAsync(string name, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync($"api/tags/delete?names={Escape(name)}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<ApiFile> UploadFileAsync(string name, string path, IReadOnlyList<string> tags, byte[] bytes, CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(name), "name");
        form.Add(new StringContent(path), "path");
        foreach (var tag in tags)
            form.Add(new StringContent(tag), "tags");

        var fileContent = new ByteArrayContent(bytes);
        var mediaType = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".html" or ".htm" => "text/html",
            ".md" => "text/markdown",
            ".txt" => "text/plain",
            _ => "application/octet-stream",
        };
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        form.Add(fileContent, "file", name);

        using var response = await _httpClient.PostAsync("api/files/cat", form, cancellationToken);
        return await ReadResponseAsync<ApiFile>(response, cancellationToken);
    }

    public async Task<string> DownloadFileAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync($"api/files/{id}/download", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return Convert.ToBase64String(await response.Content.ReadAsByteArrayAsync(cancellationToken));
    }

    public async Task DeleteFileAsync(int id, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync($"api/files/{id}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<JsonElement> GetGraphAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync("api/graph", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return await GetAsync<JsonElement>("graph", cancellationToken);

        return await ReadResponseAsync<JsonElement>(response, cancellationToken);
    }

    private async Task<T> GetAsync<T>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(relativeUrl, cancellationToken);
        return await ReadResponseAsync<T>(response, cancellationToken);
    }

    private static async Task<T> ReadResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);
        var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken: cancellationToken);
        return value ?? throw new InvalidOperationException("Ответ API пуст.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var details = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException(
            string.IsNullOrWhiteSpace(details) ? $"API вернуло {(int)response.StatusCode}." : details,
            inner: null,
            response.StatusCode);
    }

    private static string Escape(string value) => Uri.EscapeDataString(value);
}

public sealed record ApiFile(int Id, string Name, string Path, long Size);
public sealed record ApiTag(int Id, string Name, string Color);
