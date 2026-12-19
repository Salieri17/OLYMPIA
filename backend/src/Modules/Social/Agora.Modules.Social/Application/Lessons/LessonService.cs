using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Application.Accounts;
using Agora.Modules.Social.Application.Common;
using Agora.Modules.Social.Application.Contracts;
using Agora.Modules.Social.Domain;
using Microsoft.Extensions.Logging;

namespace Agora.Modules.Social.Application.Lessons;

public sealed record LessonFeedState(
    IReadOnlyList<SocialLesson> Lessons,
    IReadOnlyDictionary<Guid, SocialLessonProgress> ProgressByLesson,
    SocialLesson? CurrentLesson,
    IReadOnlyList<SocialLesson> UnlockedLessons);

public sealed class LessonService(
    ISocialRepository repository,
    IKnowledgeLessonSource knowledgeLessonSource,
    SocialAccountService accounts,
    IAiSocialTextService aiSocialText,
    TimeProvider timeProvider,
    ILogger<LessonService> logger)
{
    private const int ChunksPerLesson = 45;
    private const int MaxLessonsPerDocument = 12;
    private const int MaxAnswerLength = 2000;

    public async Task<LessonFeedState> SyncAndPrepareAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var readyDocuments = await knowledgeLessonSource.GetReadyDocumentsAsync(ownerId, cancellationToken);
        var readyDocumentIds = readyDocuments.Select(document => document.DocumentId).ToHashSet();
        var lessons = (await repository.GetLessonsByOwnerAsync(ownerId, cancellationToken)).ToList();
        var changed = false;

        var obsolete = lessons
            .Where(lesson => !readyDocumentIds.Contains(lesson.DocumentId))
            .ToArray();
        if (obsolete.Length > 0)
        {
            var obsoleteIds = obsolete.Select(lesson => lesson.Id).ToArray();
            var obsoletePosts = await repository.GetPostsByLessonsAsync(obsoleteIds, cancellationToken);
            foreach (var post in obsoletePosts)
            {
                repository.RemovePost(post);
            }

            repository.RemoveLessons(obsolete);
            foreach (var lesson in obsolete)
            {
                lessons.Remove(lesson);
            }

            changed = true;
        }

        var lessonsByDocument = lessons
            .GroupBy(lesson => lesson.DocumentId)
            .ToDictionary(group => group.Key, group => group.ToList());
        foreach (var document in readyDocuments)
        {
            if (document.Chunks.Count == 0)
            {
                continue;
            }

            var orderedChunks = document.Chunks.OrderBy(chunk => chunk.ChunkIndex).ToArray();
            var lessonCount = Math.Clamp(
                (int)Math.Ceiling(orderedChunks.Length / (double)ChunksPerLesson),
                1,
                MaxLessonsPerDocument);
            var now = timeProvider.GetUtcNow();
            lessonsByDocument.TryGetValue(document.DocumentId, out var existingLessons);
            if (existingLessons is { Count: > 0 } && existingLessons.Count == lessonCount)
            {
                var orderedExisting = existingLessons.OrderBy(lesson => lesson.LessonNumber).ToList();
                for (var index = 0; index < lessonCount; index++)
                {
                    var start = index * orderedChunks.Length / lessonCount;
                    var endExclusive = (index + 1) * orderedChunks.Length / lessonCount;
                    var slice = orderedChunks[start..endExclusive];
                    if (slice.Length == 0)
                    {
                        continue;
                    }

                    var (title, topicKey, keywords, excerpt) = BuildLessonMetadata(
                        slice,
                        orderedExisting[index].LessonNumber,
                        document.Title);
                    var lesson = orderedExisting[index];
                    if (lesson.Matches(
                            document.Title,
                            title,
                            topicKey,
                            keywords,
                            excerpt,
                            slice[0].ChunkIndex,
                            slice[^1].ChunkIndex))
                    {
                        continue;
                    }

                    // El documento se reprocesó o cambió la extracción: se actualiza la lección
                    // y se retiran sus publicaciones para regenerarlas con el contenido limpio.
                    var stalePosts = await repository.GetPostsByLessonAsync(lesson.Id, cancellationToken);
                    foreach (var post in stalePosts)
                    {
                        repository.RemovePost(post);
                    }

                    lesson.UpdateMetadata(
                        document.Title,
                        title,
                        topicKey,
                        keywords,
                        excerpt,
                        slice[0].ChunkIndex,
                        slice[^1].ChunkIndex,
                        now);
                    changed = true;
                }

                continue;
            }

            if (existingLessons is { Count: > 0 })
            {
                var obsoleteIds = existingLessons.Select(lesson => lesson.Id).ToArray();
                var obsoletePosts = await repository.GetPostsByLessonsAsync(obsoleteIds, cancellationToken);
                foreach (var post in obsoletePosts)
                {
                    repository.RemovePost(post);
                }

                repository.RemoveLessons(existingLessons);
                foreach (var lesson in existingLessons)
                {
                    lessons.Remove(lesson);
                }
            }

            var nextNumber = lessons.Count == 0 ? 1 : lessons.Max(lesson => lesson.LessonNumber) + 1;
            for (var index = 0; index < lessonCount; index++)
            {
                var start = index * orderedChunks.Length / lessonCount;
                var endExclusive = (index + 1) * orderedChunks.Length / lessonCount;
                var slice = orderedChunks[start..endExclusive];
                if (slice.Length == 0)
                {
                    continue;
                }

                var (title, topicKey, keywords, excerpt) = BuildLessonMetadata(
                    slice,
                    nextNumber + index,
                    document.Title);
                var lesson = new SocialLesson(
                    Guid.NewGuid(),
                    ownerId,
                    document.DocumentId,
                    nextNumber + index,
                    document.Title,
                    title,
                    topicKey,
                    keywords,
                    excerpt,
                    slice[0].ChunkIndex,
                    slice[^1].ChunkIndex,
                    now);
                await repository.AddLessonAsync(lesson, cancellationToken);
                lessons.Add(lesson);
                changed = true;
            }
        }

        if (changed)
        {
            await repository.SaveChangesAsync(cancellationToken);
        }

        lessons = lessons.OrderBy(lesson => lesson.LessonNumber).ToList();
        var progress = (await repository.GetLessonProgressByUserAsync(ownerId, cancellationToken))
            .GroupBy(item => item.LessonId)
            .ToDictionary(group => group.Key, group => group.First());
        var current = lessons.FirstOrDefault(lesson =>
            !progress.TryGetValue(lesson.Id, out var lessonProgress) || !lessonProgress.Completed);
        current ??= lessons.LastOrDefault();
        var unlocked = current is null
            ? []
            : lessons.Where(lesson => lesson.LessonNumber <= current.LessonNumber).ToArray();
        foreach (var lesson in unlocked)
        {
            await EnsureLessonPostsAsync(lesson, cancellationToken);
        }

        return new LessonFeedState(lessons, progress, current, unlocked);
    }

    public async Task EnsureLessonPostsAsync(SocialLesson lesson, CancellationToken cancellationToken)
    {
        var existing = await repository.GetPostsByLessonAsync(lesson.Id, cancellationToken);
        if (existing.Count > 0)
        {
            var activeProvider = aiSocialText.ProviderId;
            var usesLegacyLocalProvider = !string.Equals(activeProvider, "local-dialogue", StringComparison.OrdinalIgnoreCase) &&
                existing.Any(post => string.Equals(post.AiProvider, "local-dialogue", StringComparison.OrdinalIgnoreCase));
            if (existing.Count == SocialPostKinds.LessonKinds.Length && !usesLegacyLocalProvider)
            {
                return;
            }

            foreach (var post in existing)
            {
                repository.RemovePost(post);
            }

            await repository.SaveChangesAsync(cancellationToken);
        }

        var characters = await accounts.GetCharactersAsync(cancellationToken);
        if (characters.Count == 0)
        {
            return;
        }

        var kinds = SocialPostKinds.LessonKinds;
        for (var index = 0; index < kinds.Length; index++)
        {
            var kind = kinds[index];
            var character = characters[(ComputeStableHash($"{lesson.Id:N}|{kind}") + index) % characters.Count];
            var answerPrompt = kind switch
            {
                SocialPostKinds.Question =>
                    $"Con tus palabras, ¿cómo explicarías la idea principal de «{lesson.Title}»? Escribí tu respuesta abajo.",
                SocialPostKinds.Challenge =>
                    $"Reto de comprobación: explicá qué significa «{lesson.Title}» en este material y por qué importa. Usá al menos una idea del texto.",
                _ => null,
            };
            string content;
            string provider;
            string model;
            try
            {
                var generated = await aiSocialText.GenerateLessonPostAsync(
                    lesson.OwnerId,
                    character.Id,
                    lesson.Title,
                    kind,
                    lesson.GetKeywords(),
                    lesson.SourceExcerpt,
                    cancellationToken);
                content = generated.Content;
                provider = generated.Provider;
                model = generated.Model;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "No se pudo generar la publicación {Kind} de la lección {LessonId}; se usa plantilla local.", kind, lesson.Id);
                content = BuildFallbackPostContent(lesson, kind);
                provider = "local-template";
                model = "lesson-fallback-v1";
            }

            var topics = lesson.GetKeywords()
                .Take(3)
                .Select(SocialApiValues.NormalizeTopic)
                .Where(topic => topic.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var post = new SocialPost(
                Guid.NewGuid(),
                SocialAuthorType.Character,
                character.Id,
                content,
                SocialPostVisibility.Private,
                topics,
                true,
                "ai-generated",
                "ai-lesson",
                "platform-original",
                "owner-only",
                "approved",
                "Contenido generado por IA",
                provider,
                model,
                timeProvider.GetUtcNow(),
                kind,
                lesson.Id,
                index,
                answerPrompt,
                lesson.SourceExcerpt,
                string.Join(',', lesson.GetKeywords().Take(4)),
                lesson.OwnerId);
            await repository.AddPostAsync(post, cancellationToken);
        }

        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<SocialResult<SocialAnswerResultResponse>> SubmitAnswerAsync(
        Guid userId,
        Guid postId,
        AnswerRequest request,
        CancellationToken cancellationToken)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length < 3)
        {
            return SocialResult<SocialAnswerResultResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["content"] = ["Escribe una respuesta de al menos 3 caracteres."],
            });
        }

        if (content.Length > MaxAnswerLength)
        {
            return SocialResult<SocialAnswerResultResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["content"] = [$"La respuesta no puede superar los {MaxAnswerLength} caracteres."],
            });
        }

        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || post.LessonId is null || post.Visibility != SocialPostVisibility.Private || post.OwnerId != userId)
        {
            return SocialResult<SocialAnswerResultResponse>.NotFound("Publicación no encontrada.");
        }

        if (string.IsNullOrWhiteSpace(post.AnswerPrompt))
        {
            return SocialResult<SocialAnswerResultResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["content"] = ["Esta publicación no admite una respuesta evaluable."],
            });
        }

        var lesson = await repository.GetLessonAsync(post.LessonId.Value, cancellationToken);
        if (lesson is null || lesson.OwnerId != userId)
        {
            return SocialResult<SocialAnswerResultResponse>.NotFound("Lección no encontrada.");
        }

        var lessons = await repository.GetLessonsByOwnerAsync(userId, cancellationToken);
        var progressList = await repository.GetLessonProgressByUserAsync(userId, cancellationToken);
        var progressByLesson = progressList.ToDictionary(progress => progress.LessonId);
        var currentLesson = lessons.FirstOrDefault(item =>
            !progressByLesson.TryGetValue(item.Id, out var progress) || !progress.Completed) ?? lessons.LastOrDefault();
        if (currentLesson is not null && lesson.LessonNumber > currentLesson.LessonNumber)
        {
            return SocialResult<SocialAnswerResultResponse>.Forbidden("La lección todavía está bloqueada.");
        }

        var evaluation = AnswerEvaluator.Evaluate(
            content,
            post.ReferenceAnswer ?? lesson.SourceExcerpt,
            post.KeyConcepts ?? string.Join(',', lesson.GetKeywords()));
        var now = timeProvider.GetUtcNow();
        var answer = await repository.GetPostAnswerAsync(postId, userId, cancellationToken);
        if (answer is null)
        {
            answer = new SocialPostAnswer(postId, userId, content, evaluation.Score, evaluation.Feedback, now);
            await repository.AddPostAnswerAsync(answer, cancellationToken);
        }
        else
        {
            answer.RecordAttempt(content, evaluation.Score, evaluation.Feedback, now);
        }

        await repository.SaveChangesAsync(cancellationToken);

        var lessonPosts = await repository.GetPostsByLessonAsync(lesson.Id, cancellationToken);
        var evaluablePosts = lessonPosts
            .Where(item => !string.IsNullOrWhiteSpace(item.AnswerPrompt))
            .ToArray();
        var answers = (await repository.GetPostAnswersByUserAsync(
                userId,
                evaluablePosts.Select(item => item.Id).ToArray(),
                cancellationToken))
            .ToDictionary(item => item.PostId);
        var scoreSum = evaluablePosts.Sum(item => answers.TryGetValue(item.Id, out var itemAnswer) ? itemAnswer.BestScore : 0);
        var lessonScore = evaluablePosts.Length == 0
            ? 0
            : (int)Math.Round(scoreSum / (double)evaluablePosts.Length, MidpointRounding.AwayFromZero);
        var totalAttempts = answers.Values.Sum(item => item.Attempts);

        var lessonProgress = await repository.GetLessonProgressAsync(lesson.Id, userId, cancellationToken);
        if (lessonProgress is null)
        {
            lessonProgress = new SocialLessonProgress(lesson.Id, userId, now);
            await repository.AddLessonProgressAsync(lessonProgress, cancellationToken);
        }

        lessonProgress.RecordEvaluation(lessonScore, totalAttempts, now);
        await repository.SaveChangesAsync(cancellationToken);

        SocialLesson? nextLesson = null;
        if (lessonProgress.Completed)
        {
            nextLesson = lessons
                .Where(item => item.LessonNumber > lesson.LessonNumber)
                .OrderBy(item => item.LessonNumber)
                .FirstOrDefault();
            if (nextLesson is not null)
            {
                await EnsureLessonPostsAsync(nextLesson, cancellationToken);
            }
        }

        return SocialResult<SocialAnswerResultResponse>.Ok(new SocialAnswerResultResponse(
            postId,
            evaluation.Score,
            answer.BestScore,
            answer.Attempts,
            evaluation.Feedback,
            lesson.Id,
            lessonProgress.Score,
            lessonProgress.Completed,
            nextLesson?.LessonNumber,
            nextLesson?.Title));
    }

    private static (string Title, string TopicKey, IReadOnlyList<string> Keywords, string Excerpt) BuildLessonMetadata(
        IReadOnlyList<KnowledgeLessonChunk> slice,
        int lessonNumber,
        string documentTitle)
    {
        var contents = slice.Select(chunk => chunk.Content).ToArray();
        var keywords = LessonKeywordExtractor.ExtractKeywords(contents);
        var title = LessonKeywordExtractor.BuildTitle(keywords, lessonNumber, documentTitle);
        var topicKey = keywords.Count > 0 ? keywords[0] : $"leccion-{lessonNumber}";
        var excerpt = LessonKeywordExtractor.BuildExcerpt(contents, keywords);
        return (title, topicKey, keywords, excerpt);
    }

    private static string BuildFallbackPostContent(SocialLesson lesson, string kind)
    {
        var excerpt = LessonKeywordExtractor.BuildExcerpt([lesson.SourceExcerpt], [], maxLength: 280);
        return kind switch
        {
            SocialPostKinds.Curiosity => $"Un dato para detenerse: {excerpt} ¿Qué te llama más la atención de esto?",
            SocialPostKinds.Question =>
                $"Para pensar sobre «{lesson.Title}»: ¿cómo explicarías con tus palabras la idea principal de esta lección? Escribí tu respuesta abajo.",
            SocialPostKinds.Challenge =>
                $"Reto de comprobación de «{lesson.Title}»: explicá con tus palabras qué significa esta idea y por qué importa.",
            _ => $"Idea clave de «{lesson.Title}»: {excerpt}",
        };
    }

    private static int ComputeStableHash(string value)
    {
        uint hash = 2166136261;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= 16777619;
        }

        return (int)(hash & 0x7FFFFFFF);
    }
}
