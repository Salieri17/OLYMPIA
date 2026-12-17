using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Modules.Ai.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialAi : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ai_characters",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                role = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                tagline = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                description = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                personality = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                speaking_style = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                greeting = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                canonical_relations = table.Column<string>(type: "character varying(600)", maxLength: 600, nullable: false),
                visual_shape = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                accent_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                secondary_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                motif = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                sort_order = table.Column<int>(type: "integer", nullable: false),
                is_published = table.Column<bool>(type: "boolean", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ai_characters", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "ai_usage_logs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: true),
                capability = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                provider = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                success = table.Column<bool>(type: "boolean", nullable: false),
                latency_ms = table.Column<int>(type: "integer", nullable: false),
                input_units = table.Column<long>(type: "bigint", nullable: false),
                output_units = table.Column<long>(type: "bigint", nullable: false),
                cost_estimate_usd = table.Column<decimal>(type: "numeric(12,6)", nullable: false),
                error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ai_usage_logs", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "ai_memories",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                character_id = table.Column<Guid>(type: "uuid", nullable: false),
                summary = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ai_memories", x => x.id);
                table.ForeignKey(
                    name: "FK_ai_memories_ai_characters_character_id",
                    column: x => x.character_id,
                    principalTable: "ai_characters",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ai_messages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                character_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                content = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ai_messages", x => x.id);
                table.ForeignKey(
                    name: "FK_ai_messages_ai_characters_character_id",
                    column: x => x.character_id,
                    principalTable: "ai_characters",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ai_relationships",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                character_id = table.Column<Guid>(type: "uuid", nullable: false),
                familiarity = table.Column<int>(type: "integer", nullable: false),
                interaction_count = table.Column<int>(type: "integer", nullable: false),
                last_interaction_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ai_relationships", x => new { x.user_id, x.character_id });
                table.ForeignKey(
                    name: "FK_ai_relationships_ai_characters_character_id",
                    column: x => x.character_id,
                    principalTable: "ai_characters",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_ai_characters_code",
            table: "ai_characters",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ai_memories_character_id",
            table: "ai_memories",
            column: "character_id");

        migrationBuilder.CreateIndex(
            name: "ix_ai_memories_user_character",
            table: "ai_memories",
            columns: new[] { "user_id", "character_id" });

        migrationBuilder.CreateIndex(
            name: "IX_ai_messages_character_id",
            table: "ai_messages",
            column: "character_id");

        migrationBuilder.CreateIndex(
            name: "ix_ai_messages_user_character_created",
            table: "ai_messages",
            columns: new[] { "user_id", "character_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "IX_ai_relationships_character_id",
            table: "ai_relationships",
            column: "character_id");

        migrationBuilder.CreateIndex(
            name: "ix_ai_usage_logs_capability_created",
            table: "ai_usage_logs",
            columns: new[] { "capability", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_ai_usage_logs_user_id",
            table: "ai_usage_logs",
            column: "user_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ai_memories");

        migrationBuilder.DropTable(
            name: "ai_messages");

        migrationBuilder.DropTable(
            name: "ai_relationships");

        migrationBuilder.DropTable(
            name: "ai_usage_logs");

        migrationBuilder.DropTable(
            name: "ai_characters");
    }
}
