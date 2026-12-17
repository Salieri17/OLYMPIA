using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Modules.Avatar.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialAvatar : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "avatar_items",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                description = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: false),
                slot = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                is_starter = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_avatar_items", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "avatar_inventory",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                item_id = table.Column<Guid>(type: "uuid", nullable: false),
                acquired_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                source = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_avatar_inventory", x => new { x.user_id, x.item_id });
                table.ForeignKey(
                    name: "FK_avatar_inventory_avatar_items_item_id",
                    column: x => x.item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "avatars",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                body_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                face_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                outfit_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                hat_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                accessory_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                backpack_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                effect_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                body_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                outfit_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                material = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                animation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_avatars", x => x.user_id);
                table.ForeignKey(
                    name: "FK_avatars_avatar_items_accessory_item_id",
                    column: x => x.accessory_item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_avatars_avatar_items_backpack_item_id",
                    column: x => x.backpack_item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_avatars_avatar_items_body_item_id",
                    column: x => x.body_item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_avatars_avatar_items_effect_item_id",
                    column: x => x.effect_item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_avatars_avatar_items_face_item_id",
                    column: x => x.face_item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_avatars_avatar_items_hat_item_id",
                    column: x => x.hat_item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_avatars_avatar_items_outfit_item_id",
                    column: x => x.outfit_item_id,
                    principalTable: "avatar_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_avatar_inventory_item_id",
            table: "avatar_inventory",
            column: "item_id");

        migrationBuilder.CreateIndex(
            name: "ix_avatar_items_code",
            table: "avatar_items",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_avatars_accessory_item_id",
            table: "avatars",
            column: "accessory_item_id");

        migrationBuilder.CreateIndex(
            name: "IX_avatars_backpack_item_id",
            table: "avatars",
            column: "backpack_item_id");

        migrationBuilder.CreateIndex(
            name: "IX_avatars_body_item_id",
            table: "avatars",
            column: "body_item_id");

        migrationBuilder.CreateIndex(
            name: "IX_avatars_effect_item_id",
            table: "avatars",
            column: "effect_item_id");

        migrationBuilder.CreateIndex(
            name: "IX_avatars_face_item_id",
            table: "avatars",
            column: "face_item_id");

        migrationBuilder.CreateIndex(
            name: "IX_avatars_hat_item_id",
            table: "avatars",
            column: "hat_item_id");

        migrationBuilder.CreateIndex(
            name: "IX_avatars_outfit_item_id",
            table: "avatars",
            column: "outfit_item_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "avatar_inventory");

        migrationBuilder.DropTable(
            name: "avatars");

        migrationBuilder.DropTable(
            name: "avatar_items");
    }
}
