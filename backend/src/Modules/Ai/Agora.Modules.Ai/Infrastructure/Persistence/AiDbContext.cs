using Agora.Modules.Ai.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Ai.Infrastructure.Persistence;

public sealed class AiDbContext(DbContextOptions<AiDbContext> options) : DbContext(options)
{
    public DbSet<AiCharacter> Characters => Set<AiCharacter>();

    public DbSet<AiConversationMessage> Messages => Set<AiConversationMessage>();

    public DbSet<AiCharacterMemory> Memories => Set<AiCharacterMemory>();

    public DbSet<AiCharacterRelationship> Relationships => Set<AiCharacterRelationship>();

    public DbSet<AiUsageLog> UsageLogs => Set<AiUsageLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AiCharacter>(entity =>
        {
            entity.ToTable("ai_characters");
            entity.HasKey(character => character.Id);
            entity.Property(character => character.Id).HasColumnName("id");
            entity.Property(character => character.Code).HasColumnName("code").HasMaxLength(60).IsRequired();
            entity.Property(character => character.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
            entity.Property(character => character.Role).HasColumnName("role").HasMaxLength(80).IsRequired();
            entity.Property(character => character.Tagline).HasColumnName("tagline").HasMaxLength(180).IsRequired();
            entity.Property(character => character.Description).HasColumnName("description").HasMaxLength(600).IsRequired();
            entity.Property(character => character.Personality).HasColumnName("personality").HasMaxLength(400).IsRequired();
            entity.Property(character => character.SpeakingStyle).HasColumnName("speaking_style").HasMaxLength(300).IsRequired();
            entity.Property(character => character.Greeting).HasColumnName("greeting").HasMaxLength(400).IsRequired();
            entity.Property(character => character.CanonicalRelations).HasColumnName("canonical_relations").HasMaxLength(600).IsRequired();
            entity.Property(character => character.VisualShape).HasColumnName("visual_shape").HasMaxLength(40).IsRequired();
            entity.Property(character => character.AccentColor).HasColumnName("accent_color").HasMaxLength(7).IsRequired();
            entity.Property(character => character.SecondaryColor).HasColumnName("secondary_color").HasMaxLength(7).IsRequired();
            entity.Property(character => character.Motif).HasColumnName("motif").HasMaxLength(60).IsRequired();
            entity.Property(character => character.Age).HasColumnName("age");
            entity.Property(character => character.BodyCode).HasColumnName("body_code").HasMaxLength(40).IsRequired();
            entity.Property(character => character.FaceCode).HasColumnName("face_code").HasMaxLength(40).IsRequired();
            entity.Property(character => character.OutfitCode).HasColumnName("outfit_code").HasMaxLength(40).IsRequired();
            entity.Property(character => character.HatCode).HasColumnName("hat_code").HasMaxLength(40);
            entity.Property(character => character.AccessoryCode).HasColumnName("accessory_code").HasMaxLength(40);
            entity.Property(character => character.BackpackCode).HasColumnName("backpack_code").HasMaxLength(40);
            entity.Property(character => character.EffectCode).HasColumnName("effect_code").HasMaxLength(40);
            entity.Property(character => character.BodyColor).HasColumnName("body_color").HasMaxLength(7).IsRequired();
            entity.Property(character => character.OutfitColor).HasColumnName("outfit_color").HasMaxLength(7).IsRequired();
            entity.Property(character => character.Material).HasColumnName("material").HasMaxLength(20).IsRequired();
            entity.Property(character => character.Animation).HasColumnName("animation").HasMaxLength(20).IsRequired();
            entity.Property(character => character.SortOrder).HasColumnName("sort_order");
            entity.Property(character => character.IsPublished).HasColumnName("is_published");
            entity.Property(character => character.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(character => character.Code).IsUnique().HasDatabaseName("ix_ai_characters_code");
        });

        modelBuilder.Entity<AiConversationMessage>(entity =>
        {
            entity.ToTable("ai_messages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Id).HasColumnName("id");
            entity.Property(message => message.UserId).HasColumnName("user_id");
            entity.Property(message => message.CharacterId).HasColumnName("character_id");
            entity.Property(message => message.Role).HasColumnName("role").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(message => message.Content).HasColumnName("content").HasMaxLength(4000).IsRequired();
            entity.Property(message => message.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(message => new { message.UserId, message.CharacterId, message.CreatedAt })
                .HasDatabaseName("ix_ai_messages_user_character_created");
            entity.HasOne<AiCharacter>().WithMany().HasForeignKey(message => message.CharacterId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AiCharacterMemory>(entity =>
        {
            entity.ToTable("ai_memories");
            entity.HasKey(memory => memory.Id);
            entity.Property(memory => memory.Id).HasColumnName("id");
            entity.Property(memory => memory.UserId).HasColumnName("user_id");
            entity.Property(memory => memory.CharacterId).HasColumnName("character_id");
            entity.Property(memory => memory.Summary).HasColumnName("summary").HasMaxLength(400).IsRequired();
            entity.Property(memory => memory.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(memory => new { memory.UserId, memory.CharacterId })
                .HasDatabaseName("ix_ai_memories_user_character");
            entity.HasOne<AiCharacter>().WithMany().HasForeignKey(memory => memory.CharacterId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AiCharacterRelationship>(entity =>
        {
            entity.ToTable("ai_relationships");
            entity.HasKey(relationship => new { relationship.UserId, relationship.CharacterId });
            entity.Property(relationship => relationship.UserId).HasColumnName("user_id");
            entity.Property(relationship => relationship.CharacterId).HasColumnName("character_id");
            entity.Property(relationship => relationship.Familiarity).HasColumnName("familiarity");
            entity.Property(relationship => relationship.InteractionCount).HasColumnName("interaction_count");
            entity.Property(relationship => relationship.LastInteractionAt).HasColumnName("last_interaction_at").HasColumnType("timestamptz");
            entity.HasOne<AiCharacter>().WithMany().HasForeignKey(relationship => relationship.CharacterId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AiUsageLog>(entity =>
        {
            entity.ToTable("ai_usage_logs");
            entity.HasKey(log => log.Id);
            entity.Property(log => log.Id).HasColumnName("id");
            entity.Property(log => log.UserId).HasColumnName("user_id");
            entity.Property(log => log.Capability).HasColumnName("capability").HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(log => log.Provider).HasColumnName("provider").HasMaxLength(60).IsRequired();
            entity.Property(log => log.Model).HasColumnName("model").HasMaxLength(100).IsRequired();
            entity.Property(log => log.Success).HasColumnName("success");
            entity.Property(log => log.LatencyMs).HasColumnName("latency_ms");
            entity.Property(log => log.InputUnits).HasColumnName("input_units");
            entity.Property(log => log.OutputUnits).HasColumnName("output_units");
            entity.Property(log => log.CostEstimateUsd).HasColumnName("cost_estimate_usd").HasColumnType("numeric(12,6)");
            entity.Property(log => log.Error).HasColumnName("error").HasMaxLength(500);
            entity.Property(log => log.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.HasIndex(log => new { log.Capability, log.CreatedAt }).HasDatabaseName("ix_ai_usage_logs_capability_created");
            entity.HasIndex(log => log.UserId).HasDatabaseName("ix_ai_usage_logs_user_id");
        });
    }
}
