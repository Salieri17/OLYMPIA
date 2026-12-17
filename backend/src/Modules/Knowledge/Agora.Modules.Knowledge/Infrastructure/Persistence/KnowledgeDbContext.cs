using System.Globalization;
using Agora.Modules.Knowledge.Domain;
using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace Agora.Modules.Knowledge.Infrastructure.Persistence;

public sealed class KnowledgeDbContext(DbContextOptions<KnowledgeDbContext> options) : DbContext(options)
{
    public DbSet<KnowledgeDocument> Documents => Set<KnowledgeDocument>();

    public DbSet<DocumentChunk> Chunks => Set<DocumentChunk>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<KnowledgeDocument>(entity =>
        {
            entity.ToTable("knowledge_documents");
            entity.HasKey(document => document.Id);
            entity.Property(document => document.Id).HasColumnName("id");
            entity.Property(document => document.OwnerId).HasColumnName("owner_id");
            entity.Property(document => document.Title).HasColumnName("title").HasMaxLength(160).IsRequired();
            entity.Property(document => document.OriginalFileName).HasColumnName("original_file_name").HasMaxLength(255).IsRequired();
            entity.Property(document => document.ContentType).HasColumnName("content_type").HasMaxLength(100).IsRequired();
            entity.Property(document => document.SizeBytes).HasColumnName("size_bytes");
            entity.Property(document => document.StorageKey).HasColumnName("storage_key").HasMaxLength(300).IsRequired();
            entity.Property(document => document.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(document => document.FailureReason).HasColumnName("failure_reason").HasMaxLength(500);
            entity.Property(document => document.ExtractedCharacterCount).HasColumnName("extracted_character_count");
            entity.Property(document => document.ChunkCount).HasColumnName("chunk_count");
            entity.Property(document => document.EmbeddingModel).HasColumnName("embedding_model").HasMaxLength(100);
            entity.Property(document => document.SourceType).HasColumnName("source_type").HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(document => document.Privacy).HasColumnName("privacy").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(document => document.License).HasColumnName("license").HasMaxLength(100).IsRequired();
            entity.Property(document => document.Permissions).HasColumnName("permissions").HasMaxLength(60).IsRequired();
            entity.Property(document => document.Provenance).HasColumnName("provenance").HasMaxLength(120).IsRequired();
            entity.Property(document => document.ModerationStatus).HasColumnName("moderation_status").HasMaxLength(40).IsRequired();
            entity.Property(document => document.Author).HasColumnName("author").HasMaxLength(254).IsRequired();
            entity.Property(document => document.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(document => document.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(document => document.ProcessedAt).HasColumnName("processed_at").HasColumnType("timestamptz");
            entity.HasIndex(document => document.OwnerId).HasDatabaseName("ix_knowledge_documents_owner_id");
            entity.HasIndex(document => new { document.Status, document.CreatedAt })
                .HasDatabaseName("ix_knowledge_documents_status_created_at");
            entity.HasMany(document => document.Chunks)
                .WithOne(chunk => chunk.Document)
                .HasForeignKey(chunk => chunk.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentChunk>(entity =>
        {
            entity.ToTable("knowledge_chunks");
            entity.HasKey(chunk => chunk.Id);
            entity.Property(chunk => chunk.Id).HasColumnName("id");
            entity.Property(chunk => chunk.DocumentId).HasColumnName("document_id");
            entity.Property(chunk => chunk.OwnerId).HasColumnName("owner_id");
            entity.Property(chunk => chunk.ChunkIndex).HasColumnName("chunk_index");
            entity.Property(chunk => chunk.Content).HasColumnName("content").IsRequired();
            entity.Property(chunk => chunk.CharacterCount).HasColumnName("character_count");
            var embeddingProperty = entity.Property(chunk => chunk.Embedding)
                .HasColumnName("embedding")
                .HasColumnType("vector(384)")
                .IsRequired();
            if (Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) != true)
            {
                embeddingProperty.HasConversion(
                    value => SerializeVector(value),
                    value => DeserializeVector(value));
            }
            entity.Property(chunk => chunk.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(chunk => chunk.OwnerId).HasDatabaseName("ix_knowledge_chunks_owner_id");
            entity.HasIndex(chunk => new { chunk.DocumentId, chunk.ChunkIndex })
                .IsUnique()
                .HasDatabaseName("ix_knowledge_chunks_document_id_chunk_index");
            entity.HasIndex(chunk => chunk.Embedding)
                .HasMethod("hnsw")
                .HasOperators("vector_cosine_ops")
                .HasDatabaseName("ix_knowledge_chunks_embedding_hnsw");
        });
    }

    private static string SerializeVector(Vector vector) =>
        string.Join(',', vector.ToArray().Select(value => value.ToString("R", CultureInfo.InvariantCulture)));

    private static Vector DeserializeVector(string value) =>
        new(value.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => float.Parse(part, CultureInfo.InvariantCulture))
            .ToArray());
}
