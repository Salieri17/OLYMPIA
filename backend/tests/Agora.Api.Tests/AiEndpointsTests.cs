using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Agora.Modules.Ai.Application.Contracts;
using Agora.Modules.Ai.Domain;
using Agora.Modules.Ai.Infrastructure.Persistence;
using Agora.Modules.Identity.Application.Contracts;
using Agora.Modules.Knowledge.Application;
using Agora.Modules.Knowledge.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Api.Tests;

public sealed class AiEndpointsTests
{
    [Fact]
    public async Task AiEndpoints_RequireAuthentication()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/ai/characters")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/ai/explanations", new ExplanationRequest("gravedad", null, null))).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/ai/quizzes", new QuizRequest("gravedad", null, null, 3))).StatusCode);
    }

    [Fact]
    public async Task Characters_ReturnsCanonicalAiCharacters()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "ai.characters@example.com");

        var characters = await client.GetFromJsonAsync<IReadOnlyList<CharacterResponse>>("/api/ai/characters");
        Assert.NotNull(characters);
        Assert.Equal(8, characters.Count);
        Assert.All(characters, character => Assert.True(character.IsAi));
        Assert.Equal(8, characters.Select(character => character.Code).Distinct().Count());
        var astra = Assert.Single(characters, character => character.Code == "astra");
        Assert.Equal("Guía de astronomía", astra.Role);
        Assert.NotNull(astra.CanonicalRelations);
        Assert.NotEmpty(astra.VisualShape);

        var detail = await client.GetFromJsonAsync<CharacterResponse>($"/api/ai/characters/{astra.Id}");
        Assert.NotNull(detail);
        Assert.Equal("Astra", detail.Name);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/ai/characters/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task Explanation_GeneratesValidatedLabeledContentAndLogsUsage()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "ai.explanation@example.com");

        var response = await client.PostAsJsonAsync(
            "/api/ai/explanations",
            new ExplanationRequest("agujeros negros", null, "basico"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var explanation = await response.Content.ReadFromJsonAsync<ExplanationResponse>();
        Assert.NotNull(explanation);
        Assert.True(explanation.IsAiGenerated);
        Assert.False(string.IsNullOrWhiteSpace(explanation.Attribution));
        Assert.Equal("basico", explanation.Level);
        Assert.False(string.IsNullOrWhiteSpace(explanation.Explanation));
        Assert.NotEmpty(explanation.KeyPoints);
        Assert.Equal("local-template", explanation.Provider);
        Assert.Equal("agora-local-template-v1", explanation.Model);

        using var scope = factory.Services.CreateScope();
        var aiDb = scope.ServiceProvider.GetRequiredService<AiDbContext>();
        var log = await aiDb.UsageLogs.SingleAsync();
        Assert.True(log.Success);
        Assert.Equal("Explanation", log.Capability.ToString());
        Assert.True(log.LatencyMs >= 0);
        Assert.Equal(0m, log.CostEstimateUsd);
    }

    [Fact]
    public async Task Explanation_WithPrivateDocument_UsesItAsSource()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "ai.grounded@example.com");

        var uploadForm = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(
            "La fotosintesis convierte la luz solar en energia quimica mediante la clorofila."));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        uploadForm.Add(fileContent, "file", "biologia.txt");
        uploadForm.Add(new StringContent("Biologia"), "title");
        var upload = await client.PostAsync("/api/knowledge/documents", uploadForm);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var document = await upload.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(document);

        using (var scope = factory.Services.CreateScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<DocumentProcessor>();
            await processor.ProcessAsync(document.Id, CancellationToken.None);
        }

        var response = await client.PostAsJsonAsync(
            "/api/ai/explanations",
            new ExplanationRequest("fotosintesis", document.Id, "intermedio"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var explanation = await response.Content.ReadFromJsonAsync<ExplanationResponse>();
        Assert.NotNull(explanation);
        Assert.Single(explanation.Sources);
        Assert.Equal(document.Id, explanation.Sources[0].DocumentId);
        Assert.Contains("fotosintesis", explanation.Explanation, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Quiz_ReturnsRequestedQuestionsAndValidatesInput()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "ai.quiz@example.com");

        var response = await client.PostAsJsonAsync(
            "/api/ai/quizzes",
            new QuizRequest("sistema solar", null, "intermedio", 3));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quiz = await response.Content.ReadFromJsonAsync<QuizResponse>();
        Assert.NotNull(quiz);
        Assert.True(quiz.IsAiGenerated);
        Assert.Equal(3, quiz.Questions.Count);
        Assert.All(quiz.Questions, question =>
        {
            Assert.False(string.IsNullOrWhiteSpace(question.Prompt));
            Assert.Equal(4, question.Options.Count);
            Assert.Equal(4, question.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.InRange(question.CorrectIndex, 0, 3);
            Assert.False(string.IsNullOrWhiteSpace(question.Explanation));
        });

        var tooMany = await client.PostAsJsonAsync(
            "/api/ai/quizzes",
            new QuizRequest("sistema solar", null, "intermedio", 7));
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        var tooManyProblem = await tooMany.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(tooManyProblem);
        Assert.True(tooManyProblem.Errors.ContainsKey("questionCount"));

        var missingTopic = await client.PostAsJsonAsync(
            "/api/ai/quizzes",
            new QuizRequest(" ", null, "intermedio", 3));
        Assert.Equal(HttpStatusCode.BadRequest, missingTopic.StatusCode);
        var missingTopicProblem = await missingTopic.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(missingTopicProblem);
        Assert.True(missingTopicProblem.Errors.ContainsKey("topic"));

        var invalidLevel = await client.PostAsJsonAsync(
            "/api/ai/quizzes",
            new QuizRequest("sistema solar", null, "experto", 3));
        Assert.Equal(HttpStatusCode.BadRequest, invalidLevel.StatusCode);
        var invalidLevelProblem = await invalidLevel.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(invalidLevelProblem);
        Assert.True(invalidLevelProblem.Errors.ContainsKey("level"));
    }

    [Fact]
    public async Task CharacterChat_MaintainsBoundedMemoryRelationshipAndClearsConversation()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "ai.chat.a@example.com");
        using var otherClient = await CreateAuthenticatedClientAsync(factory, "ai.chat.b@example.com");
        var characters = await client.GetFromJsonAsync<IReadOnlyList<CharacterResponse>>("/api/ai/characters");
        var astra = Assert.Single(characters!, character => character.Code == "astra");

        var initial = await client.GetFromJsonAsync<ConversationResponse>(
            $"/api/ai/characters/{astra.Id}/conversation");
        Assert.NotNull(initial);
        Assert.Empty(initial.Messages);
        Assert.Equal(0, initial.Relationship.InteractionCount);
        Assert.Equal("nuevo", initial.Relationship.Level);
        Assert.Equal(0, initial.MemoryCount);

        var emptyMessage = await client.PostAsJsonAsync(
            $"/api/ai/characters/{astra.Id}/chat",
            new ChatRequest("   "));
        Assert.Equal(HttpStatusCode.BadRequest, emptyMessage.StatusCode);
        var emptyMessageProblem = await emptyMessage.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(emptyMessageProblem);
        Assert.True(emptyMessageProblem.Errors.ContainsKey("message"));

        ChatResponse? firstReply = null;
        for (var index = 0; index < 6; index++)
        {
            var chatResponse = await client.PostAsJsonAsync(
                $"/api/ai/characters/{astra.Id}/chat",
                new ChatRequest($"Quiero aprender sobre estrellas y orbitas, intento {index + 1}"));
            Assert.Equal(HttpStatusCode.OK, chatResponse.StatusCode);
            firstReply = await chatResponse.Content.ReadFromJsonAsync<ChatResponse>();
            Assert.NotNull(firstReply);
            Assert.True(firstReply.IsAiGenerated);
            Assert.False(string.IsNullOrWhiteSpace(firstReply.Reply));
            Assert.False(string.IsNullOrWhiteSpace(firstReply.Attribution));
        }

        Assert.NotNull(firstReply);
        Assert.Equal(6, firstReply.Relationship.InteractionCount);
        Assert.Equal(12, firstReply.Relationship.Familiarity);
        Assert.Equal("cercano", firstReply.Relationship.Level);
        Assert.Equal("local-template", firstReply.Provider);

        var conversation = await client.GetFromJsonAsync<ConversationResponse>(
            $"/api/ai/characters/{astra.Id}/conversation");
        Assert.NotNull(conversation);
        Assert.Equal(12, conversation.Messages.Count);
        Assert.Equal(5, conversation.MemoryCount);

        var otherConversation = await otherClient.GetFromJsonAsync<ConversationResponse>(
            $"/api/ai/characters/{astra.Id}/conversation");
        Assert.NotNull(otherConversation);
        Assert.Empty(otherConversation.Messages);
        Assert.Equal(0, otherConversation.Relationship.InteractionCount);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.DeleteAsync($"/api/ai/characters/{astra.Id}/conversation")).StatusCode);
        var cleared = await client.GetFromJsonAsync<ConversationResponse>(
            $"/api/ai/characters/{astra.Id}/conversation");
        Assert.NotNull(cleared);
        Assert.Empty(cleared.Messages);
        Assert.Equal(0, cleared.MemoryCount);
        Assert.Equal(0, cleared.Relationship.InteractionCount);
        Assert.Equal("nuevo", cleared.Relationship.Level);

        using var scope = factory.Services.CreateScope();
        var aiDb = scope.ServiceProvider.GetRequiredService<AiDbContext>();
        Assert.Equal(6, await aiDb.UsageLogs.CountAsync(log => log.Capability == AiCapability.CharacterDialogue && log.Success));
    }

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(AuthApiFactory factory, string email)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Password1", "Persona IA"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        return client;
    }
}
