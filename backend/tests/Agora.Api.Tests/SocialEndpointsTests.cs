using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Agora.Modules.Identity.Application.Contracts;
using Agora.Modules.Knowledge.Application;
using Agora.Modules.Knowledge.Application.Contracts;
using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Application.Contracts;
using Agora.Modules.Social.Application.World;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Api.Tests;

public sealed class SocialEndpointsTests
{
    [Fact]
    public async Task SocialEndpoints_RequireAuthentication()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/social/feed")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/social/directory")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/social/posts", new CreatePostRequest("Hola", "public", null))).StatusCode);
    }

    [Fact]
    public async Task FollowingFeed_ShowsSeededAiActivity_AndDirectoryFollowsCharacters()
    {
        using var factory = new AuthApiFactory();
        var (client, _) = await CreateAuthenticatedClientAsync(factory, "social.feed@example.com");

        var forYouWithoutDocs = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(forYouWithoutDocs);
        Assert.Empty(forYouWithoutDocs.Items);
        Assert.Null(forYouWithoutDocs.LessonProgress);

        var followingEmpty = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=following");
        Assert.NotNull(followingEmpty);
        Assert.Empty(followingEmpty.Items);

        var world = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=world");
        Assert.NotNull(world);
        Assert.Equal(16, world.Items.Count);
        Assert.All(world.Items, post =>
        {
            Assert.True(post.IsAiGenerated);
            Assert.True(post.Author.IsAi);
            Assert.Equal("public", post.Visibility);
            Assert.Equal("Actividad del mundo IA", post.FeedReason);
        });
        Assert.Contains(world.Items, post => post.CommentCount > 0 && post.ReactionTotal > 0);

        var directory = await client.GetFromJsonAsync<SocialDirectoryResponse>("/api/social/directory");
        Assert.NotNull(directory);
        var astra = Assert.Single(directory.Accounts, account =>
            account.Type == "character" && account.DisplayName == "Astra");
        Assert.True(astra.IsAi);
        Assert.False(astra.IsFollowing);
        Assert.Equal(8, directory.Accounts.Count(account => account.IsAi));

        var followResponse = await client.PostAsJsonAsync(
            "/api/social/follows",
            new FollowRequest("character", astra.Id));
        Assert.Equal(HttpStatusCode.OK, followResponse.StatusCode);
        var followState = await followResponse.Content.ReadFromJsonAsync<SocialFollowStateResponse>();
        Assert.NotNull(followState);
        Assert.True(followState.Following);

        var following = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=following");
        Assert.NotNull(following);
        Assert.Equal(2, following.Items.Count);
        Assert.All(following.Items, post =>
        {
            Assert.Equal(astra.Id, post.Author.Id);
            Assert.True(post.IsFollowingAuthor);
            Assert.True(post.IsAiGenerated);
            Assert.Equal("Contenido generado por IA", post.Attribution);
            Assert.True(post.Author.IsAi);
            Assert.NotNull(post.Author.Avatar);
            Assert.Equal("De una cuenta que sigues", post.FeedReason);
        });

        var astraPost = Assert.Single(following.Items, post =>
            post.Id == Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001"));
        var seededConversation = await client.GetFromJsonAsync<SocialCommentsResponse>(
            $"/api/social/posts/{astraPost.Id}/comments");
        Assert.NotNull(seededConversation);
        Assert.True(seededConversation.Items.Count >= 2);
        Assert.All(seededConversation.Items, comment => Assert.True(comment.IsAiGenerated));
        Assert.Contains(seededConversation.Items, comment => comment.ParentCommentId is not null);

        var unfollow = await client.DeleteAsync($"/api/social/follows/character/{astra.Id}");
        Assert.Equal(HttpStatusCode.OK, unfollow.StatusCode);
        var followingAfter = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=following");
        Assert.NotNull(followingAfter);
        Assert.Empty(followingAfter.Items);
    }

    [Fact]
    public async Task WorldFeed_GeneratesPeriodicPostWithCharacterInteraction_AndRespectsInterval()
    {
        using var factory = new AuthApiFactory();
        var (client, _) = await CreateAuthenticatedClientAsync(factory, "social.world@example.com");
        using var scope = factory.Services.CreateScope();
        var worldService = scope.ServiceProvider.GetRequiredService<SocialWorldFeedService>();

        Assert.True(await worldService.GenerateIfDueAsync());
        Assert.False(await worldService.GenerateIfDueAsync());

        var world = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=world");
        Assert.NotNull(world);
        var created = world.Items[0];
        Assert.Equal("ai-character-world", created.Provenance);
        Assert.True(created.IsAiGenerated);
        Assert.True(created.Author.IsAi);
        Assert.Equal("public", created.Visibility);
        Assert.True(created.CommentCount >= 1);
        Assert.True(created.ReactionTotal >= 2);

        var comments = await client.GetFromJsonAsync<SocialCommentsResponse>(
            $"/api/social/posts/{created.Id}/comments");
        Assert.NotNull(comments);
        var comment = Assert.Single(comments.Items);
        Assert.True(comment.IsAiGenerated);
        Assert.NotEqual(created.Author.Id, comment.Author.Id);
    }

    [Fact]
    public async Task LessonFeed_RefreshesStaleLessonMetadataAndRegeneratesPosts()
    {
        using var factory = new AuthApiFactory();
        var (client, user) = await CreateAuthenticatedClientAsync(factory, "social.stale@example.com");
        await UploadAndProcessDocumentAsync(factory, client, "Astronomía limpia");

        var initial = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(initial);
        Assert.NotEmpty(initial.Items);
        var oldPostId = initial.Items[0].Id;
        var originalTitle = initial.Items[0].LessonTitle;

        using (var scope = factory.Services.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISocialRepository>();
            var lesson = Assert.Single(
                await repository.GetLessonsByOwnerAsync(user.Id, CancellationToken.None),
                item => item.LessonNumber == 1);
            lesson.UpdateMetadata(
                "Astronomía limpia",
                "Stars Ofthe",
                "ofthe",
                ["stars", "ofthe"],
                "texto viejo roto",
                lesson.StartChunkIndex,
                lesson.EndChunkIndex,
                DateTimeOffset.UtcNow);
            await repository.SaveChangesAsync(CancellationToken.None);
        }

        var refreshed = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(refreshed);
        Assert.NotEmpty(refreshed.Items);
        Assert.DoesNotContain(refreshed.Items, post => post.Id == oldPostId);
        Assert.All(refreshed.Items, post => Assert.Equal(originalTitle, post.LessonTitle));
    }

    [Fact]
    public async Task PostsCommentsReactionsSavesFeedback_WorkAndEnforceVisibilityAndOwnership()
    {
        using var factory = new AuthApiFactory();
        var (ownerClient, owner) = await CreateAuthenticatedClientAsync(factory, "social.owner@example.com");
        var (viewerClient, _) = await CreateAuthenticatedClientAsync(factory, "social.viewer@example.com");

        var createResponse = await ownerClient.PostAsJsonAsync(
            "/api/social/posts",
            new CreatePostRequest(
                "Hoy estuve estudiando astronomía y quiero compartir una duda sobre las órbitas.",
                "followers",
                ["Astronomía", "#estrellas"]));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<SocialPostResponse>();
        Assert.NotNull(created);
        Assert.Equal("followers", created.Visibility);
        Assert.Equal(["astronomia", "estrellas"], created.Topics);
        Assert.False(created.IsAiGenerated);
        Assert.Null(created.Attribution);
        Assert.Equal("original", created.SourceType);
        Assert.Equal("user-original", created.Provenance);
        Assert.Equal("user-contributed", created.License);
        Assert.Equal("followers-only", created.Permissions);
        Assert.Equal("not_reviewed", created.ModerationStatus);
        Assert.True(created.IsAuthor);
        Assert.False(created.Author.IsAi);
        Assert.Equal(owner.DisplayName, created.Author.DisplayName);

        var aiComment = await ownerClient.GetFromJsonAsync<SocialCommentsResponse>(
            $"/api/social/posts/{created.Id}/comments");
        Assert.NotNull(aiComment);
        var generated = Assert.Single(aiComment.Items, comment => comment.IsAiGenerated);
        Assert.True(generated.Author.IsAi);
        Assert.Equal("Contenido generado por IA", generated.Attribution);
        Assert.False(string.IsNullOrWhiteSpace(generated.Content));
        Assert.True(created.CommentCount >= 1);

        Assert.Equal(HttpStatusCode.NotFound, (await viewerClient.GetAsync($"/api/social/posts/{created.Id}")).StatusCode);
        var hiddenFeed = await viewerClient.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(hiddenFeed);
        Assert.DoesNotContain(hiddenFeed.Items, post => post.Id == created.Id);

        var followOwner = await viewerClient.PostAsJsonAsync(
            "/api/social/follows",
            new FollowRequest("user", owner.Id));
        Assert.Equal(HttpStatusCode.OK, followOwner.StatusCode);

        var visible = await viewerClient.GetFromJsonAsync<SocialPostResponse>($"/api/social/posts/{created.Id}");
        Assert.NotNull(visible);
        Assert.True(visible.IsFollowingAuthor);
        Assert.False(visible.IsAuthor);

        var commentResponse = await viewerClient.PostAsJsonAsync(
            $"/api/social/posts/{created.Id}/comments",
            new AddCommentRequest("¡Buen tema! ¿Qué parte de las órbitas te intriga más?", null));
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var viewerComment = await commentResponse.Content.ReadFromJsonAsync<SocialCommentResponse>();
        Assert.NotNull(viewerComment);
        Assert.True(viewerComment.IsAuthor);
        var emptyComment = await viewerClient.PostAsJsonAsync(
            $"/api/social/posts/{created.Id}/comments",
            new AddCommentRequest("   ", null));
        Assert.Equal(HttpStatusCode.BadRequest, emptyComment.StatusCode);

        var reactionResponse = await viewerClient.PutAsJsonAsync(
            $"/api/social/posts/{created.Id}/reaction",
            new ReactionRequest("like"));
        Assert.Equal(HttpStatusCode.OK, reactionResponse.StatusCode);
        var reacted = await reactionResponse.Content.ReadFromJsonAsync<SocialPostResponse>();
        Assert.NotNull(reacted);
        Assert.Equal("like", reacted.ViewerReaction);
        Assert.True(reacted.ReactionCounts.Like >= 2);
        Assert.Equal(reacted.ReactionTotal, reacted.ReactionCounts.Like + reacted.ReactionCounts.Love + reacted.ReactionCounts.Curious);

        var toggledOff = await (await viewerClient.PutAsJsonAsync(
            $"/api/social/posts/{created.Id}/reaction",
            new ReactionRequest("like"))).Content.ReadFromJsonAsync<SocialPostResponse>();
        Assert.NotNull(toggledOff);
        Assert.Null(toggledOff.ViewerReaction);

        var saved = await (await viewerClient.PutAsync($"/api/social/posts/{created.Id}/saved", null))
            .Content.ReadFromJsonAsync<SocialPostResponse>();
        Assert.NotNull(saved);
        Assert.True(saved.IsSaved);
        var savedList = await viewerClient.GetFromJsonAsync<IReadOnlyList<SocialPostResponse>>("/api/social/saved");
        Assert.NotNull(savedList);
        Assert.Contains(savedList, post => post.Id == created.Id && post.IsSaved);
        var unsaved = await (await viewerClient.DeleteAsync($"/api/social/posts/{created.Id}/saved"))
            .Content.ReadFromJsonAsync<SocialPostResponse>();
        Assert.NotNull(unsaved);
        Assert.False(unsaved.IsSaved);

        var feedback = await (await viewerClient.PutAsJsonAsync(
            $"/api/social/posts/{created.Id}/feedback",
            new FeedbackRequest("learn-more"))).Content.ReadFromJsonAsync<SocialPostResponse>();
        Assert.NotNull(feedback);
        Assert.Equal("learn-more", feedback.ViewerFeedback);

        var invalidFeedback = await viewerClient.PutAsJsonAsync(
            $"/api/social/posts/{created.Id}/feedback",
            new FeedbackRequest("me-gusta-mucho"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidFeedback.StatusCode);

        var deleteByOther = await viewerClient.DeleteAsync($"/api/social/posts/{created.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, deleteByOther.StatusCode);

        var deleteCommentByOther = await ownerClient.DeleteAsync($"/api/social/comments/{viewerComment.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, deleteCommentByOther.StatusCode);

        var deleteByOwner = await ownerClient.DeleteAsync($"/api/social/posts/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteByOwner.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ownerClient.GetAsync($"/api/social/posts/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task AiCharactersCommentOnUserPosts_AndReplyToCommentsOnTheirPosts()
    {
        using var factory = new AuthApiFactory();
        var (client, _) = await CreateAuthenticatedClientAsync(factory, "social.ai@example.com");

        var postResponse = await client.PostAsJsonAsync(
            "/api/social/posts",
            new CreatePostRequest(
                "Quiero entender mejor cómo se forman las estrellas y las galaxias.",
                "public",
                ["astronomia"]));
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);
        var post = await postResponse.Content.ReadFromJsonAsync<SocialPostResponse>();
        Assert.NotNull(post);
        var generatedComments = await client.GetFromJsonAsync<SocialCommentsResponse>(
            $"/api/social/posts/{post.Id}/comments");
        Assert.NotNull(generatedComments);
        var aiComment = Assert.Single(generatedComments.Items, comment => comment.IsAiGenerated);
        Assert.Equal("astronomia", post.Topics[0]);
        Assert.Equal("character", aiComment.Author.Type);
        Assert.True(aiComment.Author.IsAi);

        var seededAiPostId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
        var userCommentResponse = await client.PostAsJsonAsync(
            $"/api/social/posts/{seededAiPostId}/comments",
            new AddCommentRequest("Me gustó mucho la explicación, ¿podemos ver otro ejemplo?", null));
        Assert.Equal(HttpStatusCode.Created, userCommentResponse.StatusCode);
        var userComment = await userCommentResponse.Content.ReadFromJsonAsync<SocialCommentResponse>();
        Assert.NotNull(userComment);

        var comments = await client.GetFromJsonAsync<SocialCommentsResponse>(
            $"/api/social/posts/{seededAiPostId}/comments");
        Assert.NotNull(comments);
        var reply = Assert.Single(comments.Items, comment =>
            comment.IsAiGenerated && comment.ParentCommentId == userComment.Id);
        Assert.True(reply.Author.IsAi);
        Assert.Equal("Contenido generado por IA", reply.Attribution);
        Assert.False(string.IsNullOrWhiteSpace(reply.Content));
    }

    [Fact]
    public async Task ForYouFeed_GeneratesPrivateLessonsFromDocument_AndLocksAdvancedTopics()
    {
        using var factory = new AuthApiFactory();
        var (client, _) = await CreateAuthenticatedClientAsync(factory, "social.lessons@example.com");
        var document = await UploadAndProcessDocumentAsync(factory, client, "Fundamentos de astronomía");

        var initial = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(initial);
        Assert.Equal(4, initial.Items.Count);
        Assert.Equal(4, initial.Total);
        Assert.NotNull(initial.LessonProgress);
        Assert.Equal(1, initial.LessonProgress.LessonNumber);
        Assert.True(initial.LessonProgress.TotalLessons >= 2);
        Assert.Equal(0, initial.LessonProgress.Score);
        Assert.Equal("Fundamentos de astronomía", initial.LessonProgress.SourceDocumentTitle);
        Assert.Contains(initial.Items, post => post.Kind == "concept");
        Assert.Contains(initial.Items, post => post.Kind == "curiosity");
        Assert.Contains(initial.Items, post => post.Kind == "question" && !string.IsNullOrWhiteSpace(post.AnswerPrompt));
        Assert.Contains(initial.Items, post => post.Kind == "challenge" && !string.IsNullOrWhiteSpace(post.AnswerPrompt));
        Assert.All(initial.Items, post =>
        {
            Assert.True(post.IsAiGenerated);
            Assert.Equal("Contenido generado por IA", post.Attribution);
            Assert.Equal("private", post.Visibility);
            Assert.Equal("owner-only", post.Permissions);
            Assert.Equal(1, post.LessonNumber);
            Assert.True(post.Author.IsAi);
            Assert.NotNull(post.Author.Avatar);
            Assert.Null(post.ViewerAnswer);
            Assert.True(string.IsNullOrWhiteSpace(post.AnswerPrompt) || post.Kind is "question" or "challenge");
        });

        var matchingTopicUrl =
            $"/api/social/feed?type=for-you&topic={Uri.EscapeDataString("sistema solar")}";
        var matching = await client.GetFromJsonAsync<SocialFeedResponse>(matchingTopicUrl);
        Assert.NotNull(matching);
        Assert.NotNull(matching.TopicFilter);
        Assert.Equal("matched", matching.TopicFilter.Status);
        Assert.Equal(4, matching.Items.Count);
        Assert.All(matching.Items, post => Assert.Equal(1, post.LessonNumber));

        var lockedUrl = $"/api/social/feed?type=for-you&topic={Uri.EscapeDataString("agujeros negros")}";
        var locked = await client.GetFromJsonAsync<SocialFeedResponse>(lockedUrl);
        Assert.NotNull(locked);
        Assert.Empty(locked.Items);
        Assert.NotNull(locked.TopicFilter);
        Assert.Equal("locked", locked.TopicFilter.Status);
        Assert.Contains("más avanzada", locked.TopicFilter.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("lección actual", locked.TopicFilter.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(locked.TopicFilter.LessonNumber > 1);

        var unknown = await client.GetFromJsonAsync<SocialFeedResponse>(
            $"/api/social/feed?type=for-you&topic={Uri.EscapeDataString("unicornios")}");
        Assert.NotNull(unknown);
        Assert.Empty(unknown.Items);
        Assert.NotNull(unknown.TopicFilter);
        Assert.Equal("not_found", unknown.TopicFilter.Status);

        var delete = await client.DeleteAsync($"/api/knowledge/documents/{document.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        var afterDelete = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(afterDelete);
        Assert.Empty(afterDelete.Items);
        Assert.Null(afterDelete.LessonProgress);
    }

    [Fact]
    public async Task Answer_EvaluatesResponse_UpdatesProgress_AndUnlocksNextLesson()
    {
        using var factory = new AuthApiFactory();
        var (client, _) = await CreateAuthenticatedClientAsync(factory, "social.answers@example.com");
        await UploadAndProcessDocumentAsync(factory, client, "Curso de astronomía");

        var initial = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(initial);
        var evaluable = initial.Items
            .Where(post => !string.IsNullOrWhiteSpace(post.AnswerPrompt))
            .ToArray();
        Assert.Equal(2, evaluable.Length);

        var weak = await client.PostAsJsonAsync(
            $"/api/social/posts/{evaluable[0].Id}/answer",
            new AnswerRequest("no se"));
        Assert.Equal(HttpStatusCode.OK, weak.StatusCode);
        var weakResult = await weak.Content.ReadFromJsonAsync<SocialAnswerResultResponse>();
        Assert.NotNull(weakResult);
        Assert.True(weakResult.Score < 40);
        Assert.True(weakResult.LessonScore < 20);
        Assert.False(weakResult.LessonCompleted);
        Assert.False(string.IsNullOrWhiteSpace(weakResult.Feedback));

        foreach (var post in evaluable)
        {
            var strong = await client.PostAsJsonAsync(
                $"/api/social/posts/{post.Id}/answer",
                new AnswerRequest(BuildStrongAnswer(post)));
            Assert.Equal(HttpStatusCode.OK, strong.StatusCode);
            var strongResult = await strong.Content.ReadFromJsonAsync<SocialAnswerResultResponse>();
            Assert.NotNull(strongResult);
            Assert.True(strongResult.Score >= 70);
            Assert.True(strongResult.Attempts >= 1);
            Assert.False(string.IsNullOrWhiteSpace(strongResult.Feedback));
        }

        var afterCompletion = await client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(afterCompletion);
        Assert.NotNull(afterCompletion.LessonProgress);
        Assert.Equal(2, afterCompletion.LessonProgress.LessonNumber);
        Assert.Contains(afterCompletion.Items, post => post.LessonNumber == 2);
        Assert.All(
            afterCompletion.Items.Where(post => post.LessonNumber == 1 && !string.IsNullOrWhiteSpace(post.AnswerPrompt)),
            post => Assert.NotNull(post.ViewerAnswerScore));

        var update = await client.GetFromJsonAsync<SocialPostResponse>(
            $"/api/social/posts/{evaluable[0].Id}");
        Assert.NotNull(update);
        Assert.Equal("private", update.Visibility);
        Assert.NotNull(update.ViewerAnswer);
        Assert.True(update.ViewerAnswerScore >= 70);
        Assert.NotNull(update.ViewerAnswerFeedback);

        var otherUsers = await CreateAuthenticatedClientAsync(factory, "social.answers.other@example.com");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await otherUsers.Client.GetAsync($"/api/social/posts/{evaluable[0].Id}")).StatusCode);
        var otherFeed = await otherUsers.Client.GetFromJsonAsync<SocialFeedResponse>("/api/social/feed?type=for-you");
        Assert.NotNull(otherFeed);
        Assert.Empty(otherFeed.Items);
    }

    private static string BuildStrongAnswer(SocialPostResponse post)
    {
        var keywords = string.Join(' ', post.Topics);
        return $"Según el material, {keywords} son ideas importantes porque se relacionan con el tema principal. " +
               $"Por ejemplo, comprender {keywords} permite explicar el contenido con nuestras propias palabras y razonar sobre él.";
    }

    private static async Task<KnowledgeDocumentResponse> UploadAndProcessDocumentAsync(
        AuthApiFactory factory,
        HttpClient client,
        string title)
    {
        var solar = string.Join(
            ' ',
            Enumerable.Repeat(
                "El sistema solar contiene planetas que orbitan alrededor del sol y reciben luz y gravedad.",
                700));
        var blackHoles = string.Join(
            ' ',
            Enumerable.Repeat(
                "Los agujeros negros tienen un horizonte de sucesos y una gravedad intensa que atrae la luz.",
                700));
        var content = $"{solar}\n\n{blackHoles}";

        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(fileContent, "file", "astronomia.txt");
        form.Add(new StringContent(title), "title");
        var upload = await client.PostAsync("/api/knowledge/documents", form);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var document = await upload.Content.ReadFromJsonAsync<KnowledgeDocumentResponse>();
        Assert.NotNull(document);

        using var scope = factory.Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<DocumentProcessor>();
        await processor.ProcessAsync(document.Id, CancellationToken.None);
        return document;
    }

    private static async Task<(HttpClient Client, AuthUserResponse User)> CreateAuthenticatedClientAsync(
        AuthApiFactory factory,
        string email)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });
        var displayName = email.Split('@')[0];
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Password1", displayName));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var user = await register.Content.ReadFromJsonAsync<AuthUserResponse>();
        Assert.NotNull(user);
        return (client, user);
    }
}
