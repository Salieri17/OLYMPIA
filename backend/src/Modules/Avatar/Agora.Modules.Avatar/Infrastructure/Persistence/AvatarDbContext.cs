using Agora.Modules.Avatar.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Avatar.Infrastructure.Persistence;

public sealed class AvatarDbContext(DbContextOptions<AvatarDbContext> options) : DbContext(options)
{
    public DbSet<AvatarItem> AvatarItems => Set<AvatarItem>();

    public DbSet<UserAvatar> Avatars => Set<UserAvatar>();

    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AvatarItem>(entity =>
        {
            entity.ToTable("avatar_items");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasColumnName("id");
            entity.Property(item => item.Code).HasColumnName("code").HasMaxLength(80).IsRequired();
            entity.Property(item => item.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
            entity.Property(item => item.Description).HasColumnName("description").HasMaxLength(240).IsRequired();
            entity.Property(item => item.Slot).HasColumnName("slot").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(item => item.IsStarter).HasColumnName("is_starter").IsRequired();
            entity.HasIndex(item => item.Code).IsUnique().HasDatabaseName("ix_avatar_items_code");
        });

        modelBuilder.Entity<UserAvatar>(entity =>
        {
            entity.ToTable("avatars");
            entity.HasKey(avatar => avatar.UserId);
            entity.Property(avatar => avatar.UserId).HasColumnName("user_id");
            entity.Property(avatar => avatar.BodyItemId).HasColumnName("body_item_id");
            entity.Property(avatar => avatar.FaceItemId).HasColumnName("face_item_id");
            entity.Property(avatar => avatar.OutfitItemId).HasColumnName("outfit_item_id");
            entity.Property(avatar => avatar.HatItemId).HasColumnName("hat_item_id");
            entity.Property(avatar => avatar.AccessoryItemId).HasColumnName("accessory_item_id");
            entity.Property(avatar => avatar.BackpackItemId).HasColumnName("backpack_item_id");
            entity.Property(avatar => avatar.EffectItemId).HasColumnName("effect_item_id");
            entity.Property(avatar => avatar.BodyColor).HasColumnName("body_color").HasMaxLength(7).IsRequired();
            entity.Property(avatar => avatar.OutfitColor).HasColumnName("outfit_color").HasMaxLength(7).IsRequired();
            entity.Property(avatar => avatar.Material).HasColumnName("material").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(avatar => avatar.Animation).HasColumnName("animation").HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(avatar => avatar.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(avatar => avatar.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();

            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(avatar => avatar.BodyItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(avatar => avatar.FaceItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(avatar => avatar.OutfitItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(avatar => avatar.HatItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(avatar => avatar.AccessoryItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(avatar => avatar.BackpackItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(avatar => avatar.EffectItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.ToTable("avatar_inventory");
            entity.HasKey(item => new { item.UserId, item.ItemId });
            entity.Property(item => item.UserId).HasColumnName("user_id");
            entity.Property(item => item.ItemId).HasColumnName("item_id");
            entity.Property(item => item.AcquiredAt).HasColumnName("acquired_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(item => item.Source).HasColumnName("source").HasMaxLength(40).IsRequired();
            entity.HasOne<AvatarItem>().WithMany().HasForeignKey(item => item.ItemId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
