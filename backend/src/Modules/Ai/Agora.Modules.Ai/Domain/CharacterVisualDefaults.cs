using System.Diagnostics.CodeAnalysis;

namespace Agora.Modules.Ai.Domain;

public sealed record CharacterAvatarSpec(
    int Age,
    string BodyCode,
    string FaceCode,
    string OutfitCode,
    string? HatCode,
    string? AccessoryCode,
    string? BackpackCode,
    string? EffectCode,
    string BodyColor,
    string OutfitColor,
    string Material,
    string Animation);

/// <summary>
/// Apariencia canónica por defecto de los personajes IA, pensada según su
/// personalidad y su rol. Es la fuente única para sembrar/sincronizar la base
/// de datos y para responder con valores válidos aunque una fila esté incompleta.
/// </summary>
public static class CharacterVisualDefaults
{
    private static readonly Dictionary<string, CharacterAvatarSpec> Specs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["astra"] = new(29, "body-tall", "face-calm", "outfit-explorer", null, "accessory-glasses", null, "effect-orbit", "#6C4DF6", "#8ED8FF", "glossy", "idle"),
        ["lumi"] = new(24, "body-round", "face-smile", "outfit-student", null, "accessory-glasses", "backpack-satchel", "effect-sparkles", "#7DE3C3", "#6C4DF6", "matte", "wave"),
        ["verso"] = new(41, "body-tall", "face-calm", "outfit-creator", "hat-beret", "accessory-scarf", null, null, "#FF8B7B", "#F6C453", "matte", "idle"),
        ["bit"] = new(19, "body-compact", "face-wink", "outfit-student", "hat-cap", null, "backpack-satchel", "effect-sparkles", "#C8F169", "#6C4DF6", "glossy", "bounce"),
        ["nova"] = new(27, "body-round", "face-smile", "outfit-explorer", null, "accessory-glasses", null, "effect-sparkles", "#6C4DF6", "#FF8B7B", "metallic", "bounce"),
        ["terra"] = new(33, "body-round", "face-smile", "outfit-explorer", null, "accessory-scarf", "backpack-trail", null, "#7DE3C3", "#FF8B7B", "matte", "idle"),
        ["lingua"] = new(26, "body-tall", "face-wink", "outfit-creator", "hat-beret", "accessory-scarf", null, null, "#FF8B7B", "#C8F169", "glossy", "wave"),
        ["orion"] = new(38, "body-compact", "face-calm", "outfit-student", null, "accessory-glasses", "backpack-satchel", null, "#5C6BFF", "#8ED8FF", "metallic", "idle"),
    };

    public static bool TryGet(string code, [NotNullWhen(true)] out CharacterAvatarSpec? spec) =>
        Specs.TryGetValue(code, out spec);

    public static bool IsValidHexColor(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Length == 7 &&
        value[0] == '#' &&
        value.Skip(1).All(Uri.IsHexDigit);

    public static CharacterAvatarSpec Resolve(string code, AiCharacter character) =>
        Resolve(code, new CharacterAvatarSpec(
            character.Age,
            character.BodyCode,
            character.FaceCode,
            character.OutfitCode,
            character.HatCode,
            character.AccessoryCode,
            character.BackpackCode,
            character.EffectCode,
            character.BodyColor,
            character.OutfitColor,
            character.Material,
            character.Animation));

    private static CharacterAvatarSpec Resolve(string code, CharacterAvatarSpec current)
    {
        if (!Specs.TryGetValue(code, out var defaults))
        {
            return new CharacterAvatarSpec(
                current.Age > 0 ? current.Age : 25,
                string.IsNullOrWhiteSpace(current.BodyCode) ? "body-round" : current.BodyCode,
                string.IsNullOrWhiteSpace(current.FaceCode) ? "face-smile" : current.FaceCode,
                string.IsNullOrWhiteSpace(current.OutfitCode) ? "outfit-explorer" : current.OutfitCode,
                current.HatCode,
                current.AccessoryCode,
                current.BackpackCode,
                current.EffectCode,
                IsValidHexColor(current.BodyColor) ? current.BodyColor : "#6C4DF6",
                IsValidHexColor(current.OutfitColor) ? current.OutfitColor : "#C8F169",
                string.IsNullOrWhiteSpace(current.Material) ? "matte" : current.Material,
                string.IsNullOrWhiteSpace(current.Animation) ? "idle" : current.Animation);
        }

        return new CharacterAvatarSpec(
            current.Age > 0 ? current.Age : defaults.Age,
            string.IsNullOrWhiteSpace(current.BodyCode) ? defaults.BodyCode : current.BodyCode,
            string.IsNullOrWhiteSpace(current.FaceCode) ? defaults.FaceCode : current.FaceCode,
            string.IsNullOrWhiteSpace(current.OutfitCode) ? defaults.OutfitCode : current.OutfitCode,
            current.HatCode ?? defaults.HatCode,
            current.AccessoryCode ?? defaults.AccessoryCode,
            current.BackpackCode ?? defaults.BackpackCode,
            current.EffectCode ?? defaults.EffectCode,
            IsValidHexColor(current.BodyColor) ? current.BodyColor : defaults.BodyColor,
            IsValidHexColor(current.OutfitColor) ? current.OutfitColor : defaults.OutfitColor,
            string.IsNullOrWhiteSpace(current.Material) ? defaults.Material : current.Material,
            string.IsNullOrWhiteSpace(current.Animation) ? defaults.Animation : current.Animation);
    }
}
