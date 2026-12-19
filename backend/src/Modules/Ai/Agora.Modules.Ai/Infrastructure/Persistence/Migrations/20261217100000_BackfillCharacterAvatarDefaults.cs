using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agora.Modules.Ai.Infrastructure.Persistence.Migrations;

/// <summary>
/// Repara filas de personajes creadas antes de que existieran las columnas de
/// apariencia canónica (que quedaron con valores vacíos y se renderizaban en negro).
/// La apariencia queda fijada según personalidad y rol; el inicializador también
/// sincroniza estos valores en cada arranque.
/// </summary>
public partial class BackfillCharacterAvatarDefaults : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            UPDATE ai_characters SET age = 29, body_code = 'body-tall', face_code = 'face-calm', outfit_code = 'outfit-explorer', hat_code = NULL, accessory_code = 'accessory-glasses', backpack_code = NULL, effect_code = 'effect-orbit', body_color = '#6C4DF6', outfit_color = '#8ED8FF', material = 'glossy', animation = 'idle', accent_color = '#6C4DF6', secondary_color = '#8ED8FF' WHERE code = 'astra';
            UPDATE ai_characters SET age = 24, body_code = 'body-round', face_code = 'face-smile', outfit_code = 'outfit-student', hat_code = NULL, accessory_code = 'accessory-glasses', backpack_code = 'backpack-satchel', effect_code = 'effect-sparkles', body_color = '#7DE3C3', outfit_color = '#6C4DF6', material = 'matte', animation = 'wave', accent_color = '#7DE3C3', secondary_color = '#6C4DF6' WHERE code = 'lumi';
            UPDATE ai_characters SET age = 41, body_code = 'body-tall', face_code = 'face-calm', outfit_code = 'outfit-creator', hat_code = 'hat-beret', accessory_code = 'accessory-scarf', backpack_code = NULL, effect_code = NULL, body_color = '#FF8B7B', outfit_color = '#F6C453', material = 'matte', animation = 'idle', accent_color = '#FF8B7B', secondary_color = '#F6C453' WHERE code = 'verso';
            UPDATE ai_characters SET age = 19, body_code = 'body-compact', face_code = 'face-wink', outfit_code = 'outfit-student', hat_code = 'hat-cap', accessory_code = NULL, backpack_code = 'backpack-satchel', effect_code = 'effect-sparkles', body_color = '#C8F169', outfit_color = '#6C4DF6', material = 'glossy', animation = 'bounce', accent_color = '#C8F169', secondary_color = '#6C4DF6' WHERE code = 'bit';
            UPDATE ai_characters SET age = 27, body_code = 'body-round', face_code = 'face-smile', outfit_code = 'outfit-explorer', hat_code = NULL, accessory_code = 'accessory-glasses', backpack_code = NULL, effect_code = 'effect-sparkles', body_color = '#6C4DF6', outfit_color = '#FF8B7B', material = 'metallic', animation = 'bounce', accent_color = '#6C4DF6', secondary_color = '#FF8B7B' WHERE code = 'nova';
            UPDATE ai_characters SET age = 33, body_code = 'body-round', face_code = 'face-smile', outfit_code = 'outfit-explorer', hat_code = NULL, accessory_code = 'accessory-scarf', backpack_code = 'backpack-trail', effect_code = NULL, body_color = '#7DE3C3', outfit_color = '#FF8B7B', material = 'matte', animation = 'idle', accent_color = '#7DE3C3', secondary_color = '#FF8B7B' WHERE code = 'terra';
            UPDATE ai_characters SET age = 26, body_code = 'body-tall', face_code = 'face-wink', outfit_code = 'outfit-creator', hat_code = 'hat-beret', accessory_code = 'accessory-scarf', backpack_code = NULL, effect_code = NULL, body_color = '#FF8B7B', outfit_color = '#C8F169', material = 'glossy', animation = 'wave', accent_color = '#FF8B7B', secondary_color = '#C8F169' WHERE code = 'lingua';
            UPDATE ai_characters SET age = 38, body_code = 'body-compact', face_code = 'face-calm', outfit_code = 'outfit-student', hat_code = NULL, accessory_code = 'accessory-glasses', backpack_code = 'backpack-satchel', effect_code = NULL, body_color = '#5C6BFF', outfit_color = '#8ED8FF', material = 'metallic', animation = 'idle', accent_color = '#5C6BFF', secondary_color = '#8ED8FF' WHERE code = 'orion';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // La reparación de datos no se revierte: los valores vacíos eran inválidos para la UI.
    }
}
