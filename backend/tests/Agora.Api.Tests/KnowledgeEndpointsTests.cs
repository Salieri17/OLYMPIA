using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Agora.Modules.Identity.Application.Contracts;
using Agora.Modules.Knowledge.Application;
using Agora.Modules.Knowledge.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Api.Tests;

public sealed class KnowledgeEndpointsTests
{
    [Fact]
    public async Task KnowledgeEndpoints_RequireAuthentication()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/knowledge/documents")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/knowledge/search", new SearchKnowledgeRequest("algo", 5))).StatusCode);
    }

    [Fact]
    public async Task UploadProcessSearch_ReturnsPrivateDocumentAndRelevantChunks()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "knowledge.owner@example.com");

        var uploaded = await UploadAsync(
            client,
            "La fotosintesis convierte la luz solar en energia quimica. Las plantas usan clorofila para captar la luz.",
            "biologia.txt",
            "Biología celular");
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var document = await uploaded.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(document);
        Assert.Equal("pending", document.Status);
        Assert.Equal("private", document.Privacy);
        Assert.Equal("user-upload", document.SourceType);
        Assert.Equal("owner-only", document.Permissions);
        Assert.Equal("not-required", document.ModerationStatus);
        Assert.Equal("knowledge.owner@example.com", document.Author);

        await ProcessAsync(factory, document.Id);

        var detail = await client.GetFromJsonAsync<KnowledgeDocumentResponse>(
            $"/api/knowledge/documents/{document.Id}");
        Assert.NotNull(detail);
        Assert.Equal("ready", detail.Status);
        Assert.True(detail.ChunkCount >= 1);
        Assert.True(detail.ExtractedCharacterCount > 0);
        Assert.Equal("local-hash-384-v1", detail.EmbeddingModel);
        Assert.NotNull(detail.ProcessedAt);

        var list = await client.GetFromJsonAsync<IReadOnlyList<KnowledgeDocumentResponse>>(
            "/api/knowledge/documents");
        Assert.NotNull(list);
        Assert.Contains(list, item => item.Id == document.Id && item.Status == "ready");

        var searchResponse = await client.PostAsJsonAsync(
            "/api/knowledge/search",
            new SearchKnowledgeRequest("fotosintesis energia", 5));
        Assert.Equal(HttpStatusCode.OK, searchResponse.StatusCode);
        var search = await searchResponse.Content.ReadFromJsonAsync<SearchKnowledgeResponse>();
        Assert.NotNull(search);
        Assert.NotEmpty(search.Results);
        Assert.Equal(document.Id, search.Results[0].DocumentId);
        Assert.Contains("fotosintesis", search.Results[0].Content, StringComparison.OrdinalIgnoreCase);
        Assert.True(search.Results[0].Score > 0.2);
    }

    [Fact]
    public async Task DocumentsAndSearch_AreIsolatedPerOwner_AndDeleteRemovesEverything()
    {
        using var factory = new AuthApiFactory();
        using var ownerClient = await CreateAuthenticatedClientAsync(factory, "knowledge.isolation.a@example.com");
        using var otherClient = await CreateAuthenticatedClientAsync(factory, "knowledge.isolation.b@example.com");

        const string secret = "El proyecto secreto usa un mapa estelar privado y coordenadas confidenciales.";
        var uploaded = await UploadAsync(ownerClient, secret, "secreto.txt", "Diario privado");
        var document = await uploaded.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(document);
        await ProcessAsync(factory, document.Id);

        var otherList = await otherClient.GetFromJsonAsync<IReadOnlyList<KnowledgeDocumentResponse>>(
            "/api/knowledge/documents");
        Assert.NotNull(otherList);
        Assert.Empty(otherList);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await otherClient.GetAsync($"/api/knowledge/documents/{document.Id}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await otherClient.DeleteAsync($"/api/knowledge/documents/{document.Id}")).StatusCode);

        var otherSearchResponse = await otherClient.PostAsJsonAsync(
            "/api/knowledge/search",
            new SearchKnowledgeRequest("mapa estelar secreto", 5));
        Assert.Equal(HttpStatusCode.OK, otherSearchResponse.StatusCode);
        var otherSearch = await otherSearchResponse.Content.ReadFromJsonAsync<SearchKnowledgeResponse>();
        Assert.NotNull(otherSearch);
        Assert.Empty(otherSearch.Results);

        var ownerSearchResponse = await ownerClient.PostAsJsonAsync(
            "/api/knowledge/search",
            new SearchKnowledgeRequest("mapa estelar secreto", 5));
        var ownerSearch = await ownerSearchResponse.Content.ReadFromJsonAsync<SearchKnowledgeResponse>();
        Assert.NotNull(ownerSearch);
        Assert.NotEmpty(ownerSearch.Results);
        Assert.Equal(document.Id, ownerSearch.Results[0].DocumentId);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await ownerClient.DeleteAsync($"/api/knowledge/documents/{document.Id}")).StatusCode);
        var remaining = await ownerClient.GetFromJsonAsync<IReadOnlyList<KnowledgeDocumentResponse>>(
            "/api/knowledge/documents");
        Assert.NotNull(remaining);
        Assert.Empty(remaining);
        Assert.False(Directory.Exists(factory.StoragePath) &&
                     Directory.EnumerateFiles(factory.StoragePath, "*", SearchOption.AllDirectories).Any());
    }

    [Fact]
    public async Task Upload_WhenInvalid_ReturnsValidationErrors()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "knowledge.invalid@example.com");

        var unsupported = await UploadAsync(client, "contenido", "ejecutable.exe", null);
        Assert.Equal(HttpStatusCode.BadRequest, unsupported.StatusCode);
        var problem = await unsupported.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("file"));

        using var missingFileForm = new MultipartFormDataContent();
        missingFileForm.Add(new StringContent("Solo título"), "title");
        var missingFile = await client.PostAsync("/api/knowledge/documents", missingFileForm);
        Assert.Equal(HttpStatusCode.BadRequest, missingFile.StatusCode);

        var longTitle = await UploadAsync(client, "contenido", "notas.txt", new string('x', 161));
        Assert.Equal(HttpStatusCode.BadRequest, longTitle.StatusCode);
        var longTitleProblem = await longTitle.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(longTitleProblem);
        Assert.True(longTitleProblem.Errors.ContainsKey("title"));

        var emptyQuery = await client.PostAsJsonAsync(
            "/api/knowledge/search",
            new SearchKnowledgeRequest("   ", 5));
        Assert.Equal(HttpStatusCode.BadRequest, emptyQuery.StatusCode);
        var emptyQueryProblem = await emptyQuery.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(emptyQueryProblem);
        Assert.True(emptyQueryProblem.Errors.ContainsKey("query"));

        var invalidLimit = await client.PostAsJsonAsync(
            "/api/knowledge/search",
            new SearchKnowledgeRequest("algo", 50));
        Assert.Equal(HttpStatusCode.BadRequest, invalidLimit.StatusCode);
        var invalidLimitProblem = await invalidLimit.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(invalidLimitProblem);
        Assert.True(invalidLimitProblem.Errors.ContainsKey("limit"));
    }

    [Fact]
    public async Task Processing_WhenDocumentHasNoExtractableText_MarksDocumentFailed()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "knowledge.failed@example.com");

        var uploaded = await UploadAsync(client, "   \n\t   ", "vacio.txt", null);
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var document = await uploaded.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(document);

        await ProcessAsync(factory, document.Id);

        var detail = await client.GetFromJsonAsync<KnowledgeDocumentResponse>(
            $"/api/knowledge/documents/{document.Id}");
        Assert.NotNull(detail);
        Assert.Equal("failed", detail.Status);
        Assert.False(string.IsNullOrWhiteSpace(detail.FailureReason));
        Assert.Equal(0, detail.ChunkCount);

        var searchResponse = await client.PostAsJsonAsync(
            "/api/knowledge/search",
            new SearchKnowledgeRequest("vacio", 5));
        var search = await searchResponse.Content.ReadFromJsonAsync<SearchKnowledgeResponse>();
        Assert.NotNull(search);
        Assert.Empty(search.Results);
    }

    [Fact]
    public async Task Processing_RemovesNullCharacters_AndRetryRestartsFailedDocument()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "knowledge.null@example.com");

        var uploaded = await UploadAsync(
            client,
            "Texto válido con \0 un byte nulo y \u0001 control que PostgreSQL no acepta.",
            "con-nulo.txt",
            "Con nulo");
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var document = await uploaded.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(document);
        await ProcessAsync(factory, document.Id);
        var processed = await client.GetFromJsonAsync<KnowledgeDocumentResponse>(
            $"/api/knowledge/documents/{document.Id}");
        Assert.NotNull(processed);
        Assert.Equal("ready", processed.Status);
        Assert.True(processed.ChunkCount >= 1);

        var searchResponse = await client.PostAsJsonAsync(
            "/api/knowledge/search",
            new SearchKnowledgeRequest("Texto valido", 5));
        var search = await searchResponse.Content.ReadFromJsonAsync<SearchKnowledgeResponse>();
        Assert.NotNull(search);
        Assert.NotEmpty(search.Results);
        Assert.DoesNotContain('\0', search.Results[0].Content);

        var failingUpload = await UploadAsync(client, "   ", "vacio.txt", null);
        var failingDocument = await failingUpload.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(failingDocument);
        await ProcessAsync(factory, failingDocument.Id);
        var failed = await client.GetFromJsonAsync<KnowledgeDocumentResponse>(
            $"/api/knowledge/documents/{failingDocument.Id}");
        Assert.NotNull(failed);
        Assert.Equal("failed", failed.Status);

        var retry = await client.PostAsync($"/api/knowledge/documents/{failingDocument.Id}/retry", null);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var retried = await retry.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(retried);
        Assert.Equal("pending", retried.Status);
        Assert.Null(retried.FailureReason);

        var readyUpload = await UploadAsync(client, "Contenido suficiente para indexar sin problemas.", "listo.txt", null);
        var readyDocument = await readyUpload.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(readyDocument);
        await ProcessAsync(factory, readyDocument.Id);
        var conflict = await client.PostAsync($"/api/knowledge/documents/{readyDocument.Id}/retry", null);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
    }

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(AuthApiFactory factory, string email)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Password1", "Persona Conocimiento"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        return client;
    }

    private static Task<HttpResponseMessage> UploadAsync(
        HttpClient client,
        string content,
        string fileName,
        string? title)
    {
        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(fileContent, "file", fileName);
        if (title is not null)
        {
            form.Add(new StringContent(title), "title");
        }

        return client.PostAsync("/api/knowledge/documents", form);
    }

    private static async Task ProcessAsync(AuthApiFactory factory, Guid documentId)
    {
        using var scope = factory.Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentProcessor>();
        await processor.ProcessAsync(documentId, CancellationToken.None);
    }
}
