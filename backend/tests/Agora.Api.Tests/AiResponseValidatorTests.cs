using Agora.Modules.Ai.Application.Validation;

namespace Agora.Api.Tests;

public sealed class AiResponseValidatorTests
{
    [Fact]
    public void ValidateExplanation_accepts_up_to_eight_key_points()
    {
        var json = """
        {
          "title": "Por qué el cielo es azul",
          "explanation": "La luz azul se dispersa más que la roja en la atmósfera.",
          "keyPoints": ["Uno", "Dos", "Tres", "Cuatro", "Cinco", "Seis", "Siete"]
        }
        """;

        var (content, error) = AiResponseValidator.ValidateExplanation(json);

        Assert.Null(error);
        Assert.NotNull(content);
        Assert.Equal(7, content.KeyPoints.Count);
    }

    [Fact]
    public void ValidateExplanation_rejects_more_than_eight_key_points()
    {
        var json = """
        {
          "title": "Título",
          "explanation": "Explicación suficientemente larga para superar la validación.",
          "keyPoints": ["1", "2", "3", "4", "5", "6", "7", "8", "9"]
        }
        """;

        var (content, error) = AiResponseValidator.ValidateExplanation(json);

        Assert.Null(content);
        Assert.Equal("Los puntos clave de la explicación no son válidos.", error);
    }
}
