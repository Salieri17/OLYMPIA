using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace Agora.Modules.Knowledge.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialKnowledge : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.CreateTable(
            name: "knowledge_documents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                size_bytes = table.Column<long>(type: "bigint", nullable: false),
                storage_key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                failure_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                extracted_character_count = table.Column<int>(type: "integer", nullable: false),
                chunk_count = table.Column<int>(type: "integer", nullable: false),
                embedding_model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                source_type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                privacy = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                license = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                permissions = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                provenance = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                moderation_status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                author = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                processed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_knowledge_documents", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "knowledge_chunks",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                document_id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                chunk_index = table.Column<int>(type: "integer", nullable: false),
                content = table.Column<string>(type: "text", nullable: false),
                character_count = table.Column<int>(type: "integer", nullable: false),
                embedding = table.Column<Vector>(type: "vector(384)", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_knowledge_chunks", x => x.id);
                table.ForeignKey(
                    name: "FK_knowledge_chunks_knowledge_documents_document_id",
                    column: x => x.document_id,
                    principalTable: "knowledge_documents",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_knowledge_chunks_document_id_chunk_index",
            table: "knowledge_chunks",
            columns: new[] { "document_id", "chunk_index" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_knowledge_chunks_embedding_hnsw",
            table: "knowledge_chunks",
            column: "embedding")
            .Annotation("Npgsql:IndexMethod", "hnsw")
            .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });

        migrationBuilder.CreateIndex(
            name: "ix_knowledge_chunks_owner_id",
            table: "knowledge_chunks",
            column: "owner_id");

        migrationBuilder.CreateIndex(
            name: "ix_knowledge_documents_owner_id",
            table: "knowledge_documents",
            column: "owner_id");

        migrationBuilder.CreateIndex(
            name: "ix_knowledge_documents_status_created_at",
            table: "knowledge_documents",
            columns: new[] { "status", "created_at" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "knowledge_chunks");

        migrationBuilder.DropTable(
            name: "knowledge_documents");
    }
}
