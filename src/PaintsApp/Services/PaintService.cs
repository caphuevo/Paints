using System.Net.Http.Json;
using System.Net.Http.Headers;
using PaintsApp.Models;

namespace PaintsApp.Services;

public sealed class PaintService(HttpClient httpClient) : IPaintService
{
    public async Task<(List<Paint> Items, int TotalCount)> GetPaintsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        string? searchTerm = null,
        string? colorGroupFilter = null,
        string? typeFilter = null,
        string? brandFilter = null)
    {
        var query = new Dictionary<string, string>
        {
            ["pageNumber"] = pageNumber.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["pageSize"] = pageSize.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
        AddQueryParameter(query, "searchTerm", searchTerm);
        AddQueryParameter(query, "colorGroupFilter", colorGroupFilter);
        AddQueryParameter(query, "typeFilter", typeFilter);
        AddQueryParameter(query, "brandFilter", brandFilter);
        var url = "api/paints?" + string.Join("&", query.Select(parameter =>
            $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"));
        var page = await httpClient.GetFromJsonAsync<PaintPage>(url)
            ?? throw new InvalidOperationException("The server returned an empty paint page.");

        return (page.Items, page.TotalCount);
    }

    public Task<Paint?> GetByIdAsync(int id) =>
        httpClient.GetFromJsonAsync<Paint>($"api/paints/{id}");

    public async Task AddAsync(Paint paint)
    {
        using var response = await httpClient.PostAsJsonAsync("api/paints", paint);
        await EnsureSuccessAsync(response);
    }

    public async Task UpdateAsync(Paint paint)
    {
        using var response = await httpClient.PutAsJsonAsync($"api/paints/{paint.Id}", paint);
        await EnsureSuccessAsync(response);
    }

    public async Task DeleteAsync(int id)
    {
        using var response = await httpClient.DeleteAsync($"api/paints/{id}");
        await EnsureSuccessAsync(response);
    }

    public async Task<PaintFilterOptions> GetFilterOptionsAsync() =>
        await httpClient.GetFromJsonAsync<PaintFilterOptions>("api/paints/filters")
        ?? throw new InvalidOperationException("The server returned empty filter options.");

    public async Task<PaintImportResult> ImportExcelAsync(Stream stream, string fileName)
    {
        var antiforgery = await httpClient.GetFromJsonAsync<AntiforgeryResponse>("api/antiforgery")
            ?? throw new InvalidOperationException("The server did not provide an upload security token.");
        using var content = new MultipartFormDataContent();
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        content.Add(fileContent, "file", fileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/paints/import")
        {
            Content = content
        };
        request.Headers.TryAddWithoutValidation("X-CSRF-TOKEN", antiforgery.RequestToken);
        using var response = await httpClient.SendAsync(request);
        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<PaintImportResult>()
            ?? throw new InvalidOperationException("The server returned an empty import result.");
    }

    private static void AddQueryParameter(IDictionary<string, string> query, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query[name] = value;
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var details = await response.Content.ReadAsStringAsync();
        throw new HttpRequestException(
            string.IsNullOrWhiteSpace(details) ? response.ReasonPhrase : details,
            inner: null,
            response.StatusCode);
    }

    private sealed record AntiforgeryResponse(string RequestToken);
}
