using Agora.Modules.Social.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Social.Infrastructure.Persistence;

public sealed class SocialDbContext(DbContextOptions<SocialDbContext> options) : DbContext(options)
{
    public DbSet<SocialPost> Posts => Set<SocialPost>();

    public DbSet<SocialComment> Comments => Set<SocialComment>();

    public DbSet<SocialPostReaction> Reactions => Set<SocialPostReaction>();

    public DbSet<SocialSavedPost> SavedPosts => Set<SocialSavedPost>();

    public DbSet<SocialPostFeedback> Feedback => Set<SocialPostFeedback>();

    public DbSet<SocialFollow> Follows => Set<SocialFollow>();

    public DbSet<SocialLesson> Lessons => Set<SocialLesson>();

    public DbSet<SocialLessonProgress> LessonProgress => Set<SocialLessonProgress>();

    public DbSet<SocialPostAnswer> PostAnswers => Set<SocialPostAnswer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SocialPost>(entity =>
        {
            entity.ToTable("social_posts");
            entity.HasKey(post => post.Id);
            entity.Property(post => post.Id).HasColumnName("id");
            entity.Property(post => post.AuthorType).HasColumnName("author_type").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(post => post.AuthorId).HasColumnName("author_id");
            entity.Property(post => post.OwnerId).HasColumnName("owner_id");
            entity.Property(post => post.Content).HasColumnName("content").HasMaxLength(2000).IsRequired();
            entity.Property(post => post.Visibility).HasColumnName("visibility").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(post => post.Topics).HasColumnName("topics").HasMaxLength(300).IsRequired();
            entity.Property(post => post.IsAiGenerated).HasColumnName("is_ai_generated");
            entity.Property(post => post.SourceType).HasColumnName("source_type").HasMaxLength(40).IsRequired();
            entity.Property(post => post.Provenance).HasColumnName("provenance").HasMaxLength(40).IsRequired();
            entity.Property(post => post.License).HasColumnName("license").HasMaxLength(60).IsRequired();
            entity.Property(post => post.Permissions).HasColumnName("permissions").HasMaxLength(60).IsRequired();
            entity.Property(post => post.ModerationStatus).HasColumnName("moderation_status").HasMaxLength(30).IsRequired();
            entity.Property(post => post.Attribution).HasColumnName("attribution").HasMaxLength(80);
            entity.Property(post => post.AiProvider).HasColumnName("ai_provider").HasMaxLength(60);
            entity.Property(post => post.AiModel).HasColumnName("ai_model").HasMaxLength(100);
            entity.Property(post => post.Kind).HasColumnName("kind").HasMaxLength(30).IsRequired();
            entity.Property(post => post.LessonId).HasColumnName("lesson_id");
            entity.Property(post => post.SortOrder).HasColumnName("sort_order");
            entity.Property(post => post.AnswerPrompt).HasColumnName("answer_prompt").HasMaxLength(1000);
            entity.Property(post => post.ReferenceAnswer).HasColumnName("reference_answer").HasMaxLength(4000);
            entity.Property(post => post.KeyConcepts).HasColumnName("key_concepts").HasMaxLength(400);
            entity.Property(post => post.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(post => post.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(post => post.CreatedAt).HasDatabaseName("ix_social_posts_created_at");
            entity.HasIndex(post => new { post.AuthorType, post.AuthorId }).HasDatabaseName("ix_social_posts_author");
            entity.HasIndex(post => new { post.OwnerId, post.LessonId }).HasDatabaseName("ix_social_posts_owner_lesson");
            entity.HasOne<SocialLesson>()
                .WithMany()
                .HasForeignKey(post => post.LessonId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocialComment>(entity =>
        {
            entity.ToTable("social_comments");
            entity.HasKey(comment => comment.Id);
            entity.Property(comment => comment.Id).HasColumnName("id");
            entity.Property(comment => comment.PostId).HasColumnName("post_id");
            entity.Property(comment => comment.AuthorType).HasColumnName("author_type").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(comment => comment.AuthorId).HasColumnName("author_id");
            entity.Property(comment => comment.ParentCommentId).HasColumnName("parent_comment_id");
            entity.Property(comment => comment.Content).HasColumnName("content").HasMaxLength(1000).IsRequired();
            entity.Property(comment => comment.IsAiGenerated).HasColumnName("is_ai_generated");
            entity.Property(comment => comment.SourceType).HasColumnName("source_type").HasMaxLength(40).IsRequired();
            entity.Property(comment => comment.Provenance).HasColumnName("provenance").HasMaxLength(40).IsRequired();
            entity.Property(comment => comment.ModerationStatus).HasColumnName("moderation_status").HasMaxLength(30).IsRequired();
            entity.Property(comment => comment.Attribution).HasColumnName("attribution").HasMaxLength(80);
            entity.Property(comment => comment.AiProvider).HasColumnName("ai_provider").HasMaxLength(60);
            entity.Property(comment => comment.AiModel).HasColumnName("ai_model").HasMaxLength(100);
            entity.Property(comment => comment.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(comment => new { comment.PostId, comment.CreatedAt }).HasDatabaseName("ix_social_comments_post_created");
            entity.HasOne<SocialPost>()
                .WithMany()
                .HasForeignKey(comment => comment.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocialPostReaction>(entity =>
        {
            entity.ToTable("social_post_reactions");
            entity.HasKey(reaction => new { reaction.PostId, reaction.ActorType, reaction.ActorId });
            entity.Property(reaction => reaction.PostId).HasColumnName("post_id");
            entity.Property(reaction => reaction.ActorType).HasColumnName("actor_type").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(reaction => reaction.ActorId).HasColumnName("actor_id");
            entity.Property(reaction => reaction.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(reaction => reaction.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(reaction => reaction.PostId).HasDatabaseName("ix_social_reactions_post_id");
            entity.HasOne<SocialPost>()
                .WithMany()
                .HasForeignKey(reaction => reaction.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocialSavedPost>(entity =>
        {
            entity.ToTable("social_saved_posts");
            entity.HasKey(saved => new { saved.PostId, saved.UserId });
            entity.Property(saved => saved.PostId).HasColumnName("post_id");
            entity.Property(saved => saved.UserId).HasColumnName("user_id");
            entity.Property(saved => saved.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(saved => saved.UserId).HasDatabaseName("ix_social_saved_user_id");
            entity.HasOne<SocialPost>()
                .WithMany()
                .HasForeignKey(saved => saved.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocialPostFeedback>(entity =>
        {
            entity.ToTable("social_post_feedback");
            entity.HasKey(feedback => new { feedback.PostId, feedback.UserId });
            entity.Property(feedback => feedback.PostId).HasColumnName("post_id");
            entity.Property(feedback => feedback.UserId).HasColumnName("user_id");
            entity.Property(feedback => feedback.Signal).HasColumnName("signal").HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(feedback => feedback.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(feedback => feedback.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(feedback => feedback.UserId).HasDatabaseName("ix_social_feedback_user_id");
            entity.HasOne<SocialPost>()
                .WithMany()
                .HasForeignKey(feedback => feedback.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocialFollow>(entity =>
        {
            entity.ToTable("social_follows");
            entity.HasKey(follow => new { follow.FollowerUserId, follow.TargetType, follow.TargetId });
            entity.Property(follow => follow.FollowerUserId).HasColumnName("follower_user_id");
            entity.Property(follow => follow.TargetType).HasColumnName("target_type").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(follow => follow.TargetId).HasColumnName("target_id");
            entity.Property(follow => follow.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(follow => new { follow.TargetType, follow.TargetId }).HasDatabaseName("ix_social_follows_target");
            entity.HasIndex(follow => follow.FollowerUserId).HasDatabaseName("ix_social_follows_follower");
        });

        modelBuilder.Entity<SocialLesson>(entity =>
        {
            entity.ToTable("social_lessons");
            entity.HasKey(lesson => lesson.Id);
            entity.Property(lesson => lesson.Id).HasColumnName("id");
            entity.Property(lesson => lesson.OwnerId).HasColumnName("owner_id");
            entity.Property(lesson => lesson.DocumentId).HasColumnName("document_id");
            entity.Property(lesson => lesson.LessonNumber).HasColumnName("lesson_number");
            entity.Property(lesson => lesson.DocumentTitle).HasColumnName("document_title").HasMaxLength(160).IsRequired();
            entity.Property(lesson => lesson.Title).HasColumnName("title").HasMaxLength(160).IsRequired();
            entity.Property(lesson => lesson.TopicKey).HasColumnName("topic_key").HasMaxLength(120).IsRequired();
            entity.Property(lesson => lesson.KeywordsCsv).HasColumnName("keywords_csv").HasMaxLength(400).IsRequired();
            entity.Property(lesson => lesson.SourceExcerpt).HasColumnName("source_excerpt").HasMaxLength(2000).IsRequired();
            entity.Property(lesson => lesson.StartChunkIndex).HasColumnName("start_chunk_index");
            entity.Property(lesson => lesson.EndChunkIndex).HasColumnName("end_chunk_index");
            entity.Property(lesson => lesson.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(lesson => lesson.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(lesson => new { lesson.OwnerId, lesson.DocumentId }).HasDatabaseName("ix_social_lessons_owner_document");
            entity.HasIndex(lesson => new { lesson.OwnerId, lesson.LessonNumber }).HasDatabaseName("ix_social_lessons_owner_number");
        });

        modelBuilder.Entity<SocialLessonProgress>(entity =>
        {
            entity.ToTable("social_lesson_progress");
            entity.HasKey(progress => new { progress.LessonId, progress.UserId });
            entity.Property(progress => progress.LessonId).HasColumnName("lesson_id");
            entity.Property(progress => progress.UserId).HasColumnName("user_id");
            entity.Property(progress => progress.Score).HasColumnName("score");
            entity.Property(progress => progress.Attempts).HasColumnName("attempts");
            entity.Property(progress => progress.Completed).HasColumnName("completed");
            entity.Property(progress => progress.CompletedAt).HasColumnName("completed_at").HasColumnType("timestamptz");
            entity.Property(progress => progress.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(progress => progress.UserId).HasDatabaseName("ix_social_lesson_progress_user");
            entity.HasOne<SocialLesson>()
                .WithMany()
                .HasForeignKey(progress => progress.LessonId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SocialPostAnswer>(entity =>
        {
            entity.ToTable("social_post_answers");
            entity.HasKey(answer => new { answer.PostId, answer.UserId });
            entity.Property(answer => answer.PostId).HasColumnName("post_id");
            entity.Property(answer => answer.UserId).HasColumnName("user_id");
            entity.Property(answer => answer.Content).HasColumnName("content").HasMaxLength(2000).IsRequired();
            entity.Property(answer => answer.LastScore).HasColumnName("last_score");
            entity.Property(answer => answer.BestScore).HasColumnName("best_score");
            entity.Property(answer => answer.Attempts).HasColumnName("attempts");
            entity.Property(answer => answer.Feedback).HasColumnName("feedback").HasMaxLength(500).IsRequired();
            entity.Property(answer => answer.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(answer => answer.UserId).HasDatabaseName("ix_social_post_answers_user");
            entity.HasOne<SocialPost>()
                .WithMany()
                .HasForeignKey(answer => answer.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
