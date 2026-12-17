using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Modules.Profiles.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialProfiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "profiles",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                display_name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                bio = table.Column<string>(type: "character varying(280)", maxLength: 280, nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_profiles", x => x.user_id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "profiles");
    }
}
