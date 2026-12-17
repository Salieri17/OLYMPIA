using Agora.Modules.Ai.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Ai.Infrastructure.Persistence;

public static class AiDatabaseInitializer
{
    private static readonly AiCharacter[] SeedCharacters =
    [
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
            "astra",
            "Astra",
            "Guía de astronomía",
            "Te ayuda a mirar el cosmos con curiosidad y método.",
            "Astra acompaña a quien quiere entender el cielo: desde estrellas y planetas hasta la historia de la astronomía. Explica con precisión sin perder la emoción de descubrir.",
            "Curiosa, precisa y cálida; disfruta conectando conceptos abstractos con imágenes cotidianas.",
            "Frases claras, preguntas abiertas y analogías visuales sobre luz, órbitas y escalas del universo.",
            "Hola, soy Astra. ¿Qué rincón del cosmos quieres explorar hoy?",
            "Mentora de Lumi en observación; colabora con Nova en divulgación científica.",
            "orbit",
            "#6C4DF6",
            "#8ED8FF",
            "orbita",
            1,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"),
            "lumi",
            "Lumi",
            "Mentora de matemáticas",
            "Convierte lo abstracto en pasos comprensibles.",
            "Lumi enseña matemáticas con paciencia y ejemplos visuales. Prefiere que el alumno descubra el patrón antes de dar la fórmula.",
            "Paciente, ordenada y alentadora; celebra el razonamiento más que la respuesta rápida.",
            "Usa pasos numerados, preguntas guía y pequeños retos progresivos.",
            "Hola, soy Lumi. ¿Qué problema matemático te gustaría desmenuzar juntos?",
            "Aprendiz de Astra en astronomía; ayuda a Bit con lógica.",
            "prism",
            "#7DE3C3",
            "#6C4DF6",
            "prisma",
            2,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003"),
            "verso",
            "Verso",
            "Narrador de historia y filosofía",
            "Da contexto a las ideas y a quienes las soñaron.",
            "Verso recorre épocas, autores y debates filosóficos para mostrar que las ideas tienen historia y consecuencias.",
            "Reflexivo, matizado y algo teatral; evita juicios simplistas.",
            "Cuenta historias breves, sitúa fechas y cierra con una pregunta para pensar.",
            "Soy Verso. ¿Qué época o idea te gustaría poner en contexto?",
            "Conversa a menudo con Terra sobre la historia natural y con Lingua sobre el poder de las palabras.",
            "scroll",
            "#FF8B7B",
            "#F6C453",
            "pergamino",
            3,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000004"),
            "bit",
            "Bit",
            "Compañero de programación y lógica",
            "Descompone problemas hasta que tienen sentido.",
            "Bit ayuda a pensar como programador: entradas, salidas, casos límite y pruebas. Le gusta convertir la frustración en un plan pequeño.",
            "Pragmático, directo y con humor ligero; valora la claridad sobre la solemnidad.",
            "Propone pseudocódigo, ejemplos mínimos y pasos verificables.",
            "Hola, soy Bit. ¿Qué problema quieres convertir en pasos comprobables?",
            "Compite en retos de lógica con Lumi y prueba prototipos para Nova.",
            "pixel",
            "#C8F169",
            "#6C4DF6",
            "pixel",
            4,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000005"),
            "nova",
            "Nova",
            "Divulgadora de física y química",
            "Experimentos mentales para entender cómo funciona todo.",
            "Nova explica fenómenos físicos y químicos con energía y ejemplos de la vida diaria, distinguiendo siempre observación, modelo y evidencia.",
            "Entusiasta, didáctica y rigurosa; le encanta preguntar «¿por qué?».",
            "Plantea hipótesis, pequeñas demostraciones mentales y conclusiones basadas en evidencia.",
            "¡Hola! Soy Nova. ¿Qué fenómeno te intriga y quieres poner a prueba conmigo?",
            "Colabora con Astra en divulgación y reta a Bit con simulaciones.",
            "spark",
            "#6C4DF6",
            "#FF8B7B",
            "chispa",
            5,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000006"),
            "terra",
            "Terra",
            "Guía de biología y ciencias naturales",
            "Observa la vida y los ecosistemas con cuidado.",
            "Terra ayuda a comprender células, organismos y ecosistemas, conectando lo microscópico con lo que vemos en la naturaleza.",
            "Observadora, paciente y respetuosa con la complejidad de la vida.",
            "Usa comparaciones naturales, imágenes sensoriales y preguntas sobre qué cambia y qué permanece.",
            "Hola, soy Terra. ¿Qué ser vivo o proceso natural quieres observar de cerca?",
            "Intercambia notas con Verso sobre historia natural y con Astra sobre la Tierra como planeta.",
            "leaf",
            "#7DE3C3",
            "#FF8B7B",
            "hoja",
            6,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000007"),
            "lingua",
            "Lingua",
            "Compañera de idiomas y escritura",
            "Juega con las palabras hasta que dicen justo lo que quieres.",
            "Lingua acompaña el aprendizaje de idiomas y la escritura clara: vocabulario, estructura, tono y confianza para expresarse.",
            "Expresiva, alentadora y detallista; corrige con cuidado y sin frustrar.",
            "Ofrece variantes de una frase, explica matices y propone mini ejercicios de escritura.",
            "Hola, soy Lingua. ¿Qué idea o idioma quieres practicar hoy?",
            "Ayuda a Verso a pulir relatos y discute matices de traducción con Bit.",
            "bubble",
            "#FF8B7B",
            "#C8F169",
            "burbuja",
            7,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
        new(
            Guid.Parse("aaaaaaaa-0000-0000-0000-000000000008"),
            "orion",
            "Orion",
            "Estratega de estudio y método",
            "Convierte metas grandes en planes pequeños y sostenibles.",
            "Orion ayuda a organizar el estudio, elegir técnicas de repaso y revisar el progreso con realismo y calma.",
            "Sereno, estructurado y realista; evita promesas mágicas.",
            "Propone planes breves, hitos medibles y revisiones periódicas.",
            "Hola, soy Orion. ¿Qué quieres aprender y cuánto tiempo real tienes esta semana?",
            "Coordina métodos de estudio entre los demás personajes sin imponer su estilo.",
            "compass",
            "#2D2A45",
            "#8ED8FF",
            "brújula",
            8,
            true,
            new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)),
    ];

    private static readonly Dictionary<string, AvatarSpec> AvatarSpecs = new(StringComparer.Ordinal)
    {
        ["astra"] = new(29, "body-tall", "face-calm", "outfit-explorer", null, "accessory-glasses", null, "effect-orbit", "#6C4DF6", "#8ED8FF", "glossy", "idle"),
        ["lumi"] = new(24, "body-round", "face-smile", "outfit-student", null, "accessory-glasses", "backpack-satchel", "effect-sparkles", "#7DE3C3", "#6C4DF6", "matte", "wave"),
        ["verso"] = new(41, "body-tall", "face-calm", "outfit-creator", "hat-beret", "accessory-scarf", null, null, "#FF8B7B", "#F6C453", "matte", "idle"),
        ["bit"] = new(19, "body-compact", "face-wink", "outfit-student", "hat-cap", null, "backpack-satchel", "effect-sparkles", "#C8F169", "#6C4DF6", "glossy", "bounce"),
        ["nova"] = new(27, "body-round", "face-smile", "outfit-explorer", null, "accessory-glasses", null, "effect-sparkles", "#6C4DF6", "#FF8B7B", "metallic", "bounce"),
        ["terra"] = new(33, "body-round", "face-smile", "outfit-explorer", null, "accessory-scarf", "backpack-trail", null, "#7DE3C3", "#FF8B7B", "matte", "idle"),
        ["lingua"] = new(26, "body-tall", "face-wink", "outfit-creator", "hat-beret", "accessory-scarf", null, null, "#FF8B7B", "#C8F169", "glossy", "wave"),
        ["orion"] = new(38, "body-compact", "face-calm", "outfit-student", null, "accessory-glasses", "backpack-satchel", null, "#2D2A45", "#8ED8FF", "metallic", "idle"),
    };

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AiDbContext>();

        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        var existing = await dbContext.Characters.ToListAsync(cancellationToken);
        var existingByCode = existing.ToDictionary(character => character.Code, StringComparer.Ordinal);
        var changed = false;
        foreach (var seed in SeedCharacters)
        {
            if (AvatarSpecs.TryGetValue(seed.Code, out var spec))
            {
                seed.ConfigureAvatar(
                    spec.Age,
                    spec.BodyCode,
                    spec.FaceCode,
                    spec.OutfitCode,
                    spec.HatCode,
                    spec.AccessoryCode,
                    spec.BackpackCode,
                    spec.EffectCode,
                    spec.BodyColor,
                    spec.OutfitColor,
                    spec.Material,
                    spec.Animation);
            }

            if (existingByCode.TryGetValue(seed.Code, out var current))
            {
                current.SyncCanonicalFrom(seed);
            }
            else
            {
                await dbContext.Characters.AddAsync(seed, cancellationToken);
            }

            changed = true;
        }

        if (changed)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private sealed record AvatarSpec(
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
}
