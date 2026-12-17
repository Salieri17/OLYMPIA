using Agora.Modules.Profiles.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Profiles.Infrastructure.Persistence;

public sealed class ProfilesDbContext(DbContextOptions<ProfilesDbContext> options) : DbContext(options)
{
    public DbSet<Profile> Profiles => Set<Profile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Profile>(entity =>
        {
            entity.ToTable("profiles");
            entity.HasKey(profile => profile.UserId);
            entity.Property(profile => profile.UserId).HasColumnName("user_id");
            entity.Property(profile => profile.DisplayName).HasColumnName("display_name").HasMaxLength(60).IsRequired();
            entity.Property(profile => profile.Bio).HasColumnName("bio").HasMaxLength(280);
            entity.Property(profile => profile.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").IsRequired();
            entity.Property(profile => profile.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").IsRequired();
        });
    }
}
