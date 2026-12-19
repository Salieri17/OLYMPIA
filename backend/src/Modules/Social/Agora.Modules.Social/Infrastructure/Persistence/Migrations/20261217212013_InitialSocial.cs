using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Modules.Social.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialSocial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "social_follows",
            columns: table => new
            {
                follower_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                target_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                target_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_follows", x => new { x.follower_user_id, x.target_type, x.target_id });
            });

        migrationBuilder.CreateTable(
            name: "social_posts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                author_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                author_id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                content = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                visibility = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                topics = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                is_ai_generated = table.Column<bool>(type: "boolean", nullable: false),
                source_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                provenance = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                license = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                permissions = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                moderation_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                attribution = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                ai_provider = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                ai_model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_posts", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "social_comments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                post_id = table.Column<Guid>(type: "uuid", nullable: false),
                author_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                author_id = table.Column<Guid>(type: "uuid", nullable: false),
                parent_comment_id = table.Column<Guid>(type: "uuid", nullable: true),
                content = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                is_ai_generated = table.Column<bool>(type: "boolean", nullable: false),
                source_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                provenance = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                moderation_status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                attribution = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                ai_provider = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                ai_model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_comments", x => x.id);
                table.ForeignKey(
                    name: "FK_social_comments_social_posts_post_id",
                    column: x => x.post_id,
                    principalTable: "social_posts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "social_post_feedback",
            columns: table => new
            {
                post_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                signal = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_post_feedback", x => new { x.post_id, x.user_id });
                table.ForeignKey(
                    name: "FK_social_post_feedback_social_posts_post_id",
                    column: x => x.post_id,
                    principalTable: "social_posts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "social_post_reactions",
            columns: table => new
            {
                post_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_post_reactions", x => new { x.post_id, x.actor_type, x.actor_id });
                table.ForeignKey(
                    name: "FK_social_post_reactions_social_posts_post_id",
                    column: x => x.post_id,
                    principalTable: "social_posts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "social_saved_posts",
            columns: table => new
            {
                post_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_saved_posts", x => new { x.post_id, x.user_id });
                table.ForeignKey(
                    name: "FK_social_saved_posts_social_posts_post_id",
                    column: x => x.post_id,
                    principalTable: "social_posts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_social_comments_post_created",
            table: "social_comments",
            columns: new[] { "post_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_social_follows_follower",
            table: "social_follows",
            column: "follower_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_social_follows_target",
            table: "social_follows",
            columns: new[] { "target_type", "target_id" });

        migrationBuilder.CreateIndex(
            name: "ix_social_feedback_user_id",
            table: "social_post_feedback",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_social_reactions_post_id",
            table: "social_post_reactions",
            column: "post_id");

        migrationBuilder.CreateIndex(
            name: "ix_social_posts_author",
            table: "social_posts",
            columns: new[] { "author_type", "author_id" });

        migrationBuilder.CreateIndex(
            name: "ix_social_posts_created_at",
            table: "social_posts",
            column: "created_at");

        migrationBuilder.CreateIndex(
            name: "ix_social_saved_user_id",
            table: "social_saved_posts",
            column: "user_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "social_comments");

        migrationBuilder.DropTable(
            name: "social_follows");

        migrationBuilder.DropTable(
            name: "social_post_feedback");

        migrationBuilder.DropTable(
            name: "social_post_reactions");

        migrationBuilder.DropTable(
            name: "social_saved_posts");

        migrationBuilder.DropTable(
            name: "social_posts");
    }
}
