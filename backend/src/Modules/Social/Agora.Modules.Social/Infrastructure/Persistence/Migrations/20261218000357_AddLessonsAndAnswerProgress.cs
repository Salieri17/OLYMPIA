using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Modules.Social.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddLessonsAndAnswerProgress : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "answer_prompt",
            table: "social_posts",
            type: "character varying(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "key_concepts",
            table: "social_posts",
            type: "character varying(400)",
            maxLength: 400,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "kind",
            table: "social_posts",
            type: "character varying(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<Guid>(
            name: "lesson_id",
            table: "social_posts",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "reference_answer",
            table: "social_posts",
            type: "character varying(4000)",
            maxLength: 4000,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "sort_order",
            table: "social_posts",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "social_lessons",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                document_id = table.Column<Guid>(type: "uuid", nullable: false),
                lesson_number = table.Column<int>(type: "integer", nullable: false),
                document_title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                topic_key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                keywords_csv = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                source_excerpt = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                start_chunk_index = table.Column<int>(type: "integer", nullable: false),
                end_chunk_index = table.Column<int>(type: "integer", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_lessons", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "social_post_answers",
            columns: table => new
            {
                post_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                content = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                last_score = table.Column<int>(type: "integer", nullable: false),
                best_score = table.Column<int>(type: "integer", nullable: false),
                attempts = table.Column<int>(type: "integer", nullable: false),
                feedback = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_post_answers", x => new { x.post_id, x.user_id });
                table.ForeignKey(
                    name: "FK_social_post_answers_social_posts_post_id",
                    column: x => x.post_id,
                    principalTable: "social_posts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "social_lesson_progress",
            columns: table => new
            {
                lesson_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                score = table.Column<int>(type: "integer", nullable: false),
                attempts = table.Column<int>(type: "integer", nullable: false),
                completed = table.Column<bool>(type: "boolean", nullable: false),
                completed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_social_lesson_progress", x => new { x.lesson_id, x.user_id });
                table.ForeignKey(
                    name: "FK_social_lesson_progress_social_lessons_lesson_id",
                    column: x => x.lesson_id,
                    principalTable: "social_lessons",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_social_posts_lesson_id",
            table: "social_posts",
            column: "lesson_id");

        migrationBuilder.CreateIndex(
            name: "ix_social_posts_owner_lesson",
            table: "social_posts",
            columns: new[] { "owner_id", "lesson_id" });

        migrationBuilder.CreateIndex(
            name: "ix_social_lesson_progress_user",
            table: "social_lesson_progress",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_social_lessons_owner_document",
            table: "social_lessons",
            columns: new[] { "owner_id", "document_id" });

        migrationBuilder.CreateIndex(
            name: "ix_social_lessons_owner_number",
            table: "social_lessons",
            columns: new[] { "owner_id", "lesson_number" });

        migrationBuilder.CreateIndex(
            name: "ix_social_post_answers_user",
            table: "social_post_answers",
            column: "user_id");

        migrationBuilder.AddForeignKey(
            name: "FK_social_posts_social_lessons_lesson_id",
            table: "social_posts",
            column: "lesson_id",
            principalTable: "social_lessons",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_social_posts_social_lessons_lesson_id",
            table: "social_posts");

        migrationBuilder.DropTable(
            name: "social_lesson_progress");

        migrationBuilder.DropTable(
            name: "social_post_answers");

        migrationBuilder.DropTable(
            name: "social_lessons");

        migrationBuilder.DropIndex(
            name: "IX_social_posts_lesson_id",
            table: "social_posts");

        migrationBuilder.DropIndex(
            name: "ix_social_posts_owner_lesson",
            table: "social_posts");

        migrationBuilder.DropColumn(
            name: "answer_prompt",
            table: "social_posts");

        migrationBuilder.DropColumn(
            name: "key_concepts",
            table: "social_posts");

        migrationBuilder.DropColumn(
            name: "kind",
            table: "social_posts");

        migrationBuilder.DropColumn(
            name: "lesson_id",
            table: "social_posts");

        migrationBuilder.DropColumn(
            name: "reference_answer",
            table: "social_posts");

        migrationBuilder.DropColumn(
            name: "sort_order",
            table: "social_posts");
    }
}
