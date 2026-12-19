using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Social.Application.Abstractions;

namespace Agora.Modules.Social.Application.Lessons;

/// <summary>
/// Cuando el propietario elimina un documento privado, elimina también las lecciones,
/// publicaciones privadas derivadas y respuestas asociadas para no conservar contenido
/// generado a partir de información que el usuario decidió borrar.
/// </summary>
public sealed class SocialKnowledgeCleanupHandler(ISocialRepository repository) : IKnowledgeDocumentCleanupHandler
{
    public async Task OnDocumentDeletedAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var lessons = (await repository.GetLessonsByOwnerAsync(ownerId, cancellationToken))
            .Where(lesson => lesson.DocumentId == documentId)
            .ToArray();
        if (lessons.Length == 0)
        {
            return;
        }

        var lessonIds = lessons.Select(lesson => lesson.Id).ToArray();
        var posts = await repository.GetPostsByLessonsAsync(lessonIds, cancellationToken);
        foreach (var post in posts)
        {
            repository.RemovePost(post);
        }

        repository.RemoveLessons(lessons);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
