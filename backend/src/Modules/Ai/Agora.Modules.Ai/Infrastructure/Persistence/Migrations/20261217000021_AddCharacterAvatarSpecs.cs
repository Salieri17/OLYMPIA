using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Modules.Ai.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddCharacterAvatarSpecs : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "accessory_code",
            table: "ai_characters",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "age",
            table: "ai_characters",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "animation",
            table: "ai_characters",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "backpack_code",
            table: "ai_characters",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "body_code",
            table: "ai_characters",
            type: "character varying(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "body_color",
            table: "ai_characters",
            type: "character varying(7)",
            maxLength: 7,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "effect_code",
            table: "ai_characters",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "face_code",
            table: "ai_characters",
            type: "character varying(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "hat_code",
            table: "ai_characters",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "material",
            table: "ai_characters",
            type: "character varying(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "outfit_code",
            table: "ai_characters",
            type: "character varying(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "outfit_color",
            table: "ai_characters",
            type: "character varying(7)",
            maxLength: 7,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "accessory_code",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "age",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "animation",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "backpack_code",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "body_code",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "body_color",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "effect_code",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "face_code",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "hat_code",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "material",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "outfit_code",
            table: "ai_characters");

        migrationBuilder.DropColumn(
            name: "outfit_color",
            table: "ai_characters");
    }
}
