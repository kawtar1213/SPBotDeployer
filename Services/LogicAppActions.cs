using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

public class LogicAppActions
{
    private readonly HttpClient _httpClient;

    public LogicAppActions(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GetFilesFromSharePointAsync(string token)
    {
        string siteIdEncoded = "digifabmaroc.sharepoint.com%2C7388a8a5-6990-4540-81fe-42ab826900eb%2Ce6eff2fe-4a0d-45b1-88c1-9817d90998ce";
        string listId = "f500ab93-baac-4c4a-bc6c-13b6e7c31e78";

        string requestUri = $"https://graph.microsoft.com/v1.0/sites/{siteIdEncoded}/lists/{listId}/items?expand=fields";

        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(requestUri);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<byte[]> DownloadFileFromGraphAsync(string itemId, string token)
    {
        string siteIdEncoded = "digifabmaroc.sharepoint.com%2C7388a8a5-6990-4540-81fe-42ab826900eb%2Ce6eff2fe-4a0d-45b1-88c1-9817d90998ce";
        string listId = "f500ab93-baac-4c4a-bc6c-13b6e7c31e78";

        string downloadUri = $"https://graph.microsoft.com/v1.0/sites/{siteIdEncoded}/lists/{listId}/items/{itemId}/driveItem/content";

        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(downloadUri);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync();
    }

   public async Task<HttpResponseMessage> UploadToBlobWithSasAsync(string blobSasUrl, string fileName, byte[] fileBytes)
{
        // Construire l'URL complète en ajoutant le nom du fichier (avec slash)
    string safeFileName = Uri.EscapeDataString(fileName); // très important
    string uploadUri = $"{blobSasUrl}/{fileName}";

    using var client = new HttpClient();

    var request = new HttpRequestMessage(HttpMethod.Put, uploadUri);
    request.Headers.Add("x-ms-blob-type", "BlockBlob");
    request.Content = new ByteArrayContent(fileBytes);

    // Ne pas ajouter Authorization : le SAS dans l'URL suffit

    return await client.SendAsync(request);
}


    public async Task<HttpResponseMessage> GetBlobMetadataAsync(string blobMetadataUri)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, blobMetadataUri);
        request.Headers.Add("x-ms-version", "2020-10-02");

        return await _httpClient.SendAsync(request);
    }

    public async Task<HttpResponseMessage> OverwriteBlobMetadataAsync(string blobUri, Dictionary<string, string> metadata)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, blobUri + "&comp=metadata");

        foreach (var entry in metadata)
        {
            request.Headers.Add("x-ms-meta-" + entry.Key, entry.Value);
        }

        return await _httpClient.SendAsync(request);
    }
    
    public async Task<HttpResponseMessage> CheckSasUriAsync(string uri)
    {
        var request = new HttpRequestMessage(HttpMethod.Head, uri);
        request.Headers.Add("x-ms-version", "2020-10-02");

        return await _httpClient.SendAsync(request);
    }
}
