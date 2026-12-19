using System.Text;

namespace Agora.Modules.Knowledge.Application;

/// <summary>
/// Limpia texto extraído de documentos antes de fragmentarlo o guardarlo en PostgreSQL.
/// Elimina bytes nulos y caracteres de control/surrogados inválidos que el encuadre
/// de algunos PDFs produce y que PostgreSQL rechaza en columnas UTF-8; normaliza
/// ligaduras tipográficas y espacios especiales para que el texto sea legible.
/// </summary>
public static class TextSanitizer
{
    public static string Sanitize(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character == '\0')
            {
                continue;
            }

            if (TryNormalizeSpecialCharacter(character, out var replacement))
            {
                builder.Append(replacement);
                continue;
            }

            if (character == '\r')
            {
                builder.Append('\n');
                continue;
            }

            if (char.IsHighSurrogate(character))
            {
                if (index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
                {
                    builder.Append(character);
                    builder.Append(value[index + 1]);
                    index++;
                }

                continue;
            }

            if (char.IsLowSurrogate(character))
            {
                continue;
            }

            if (char.IsControl(character) && character is not ('\n' or '\t'))
            {
                continue;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    private static bool TryNormalizeSpecialCharacter(char character, out string replacement)
    {
        replacement = character switch
        {
            '\u00A0' => " ",
            '\u200B' => string.Empty,
            '\u200C' => string.Empty,
            '\u200D' => string.Empty,
            '\uFEFF' => string.Empty,
            '\u00AD' => string.Empty,
            '\uFB00' => "ff",
            '\uFB01' => "fi",
            '\uFB02' => "fl",
            '\uFB03' => "ffi",
            '\uFB04' => "ffl",
            '\uFB05' => "st",
            '\uFB06' => "st",
            _ => null!,
        };
        return replacement is not null;
    }
}
