using Agora.Modules.Knowledge.Application;
using Agora.Modules.Social.Application.Lessons;

namespace Agora.Api.Tests;

public sealed class ContentProcessingTests
{
    [Fact]
    public void TextSanitizer_NormalizesLigaturesSpecialSpacesAndNulls()
    {
        var cleaned = TextSanitizer.Sanitize("deﬁnición\u00A0a\u200Bb\u0000 ﬁn");

        Assert.Equal("definición ab fin", cleaned);
    }

    [Fact]
    public void LessonKeywordExtractor_IgnoresCorruptConcatenatedStopwords()
    {
        var keywords = LessonKeywordExtractor.ExtractKeywords(
        [
            "The motion of the stars and stars of the sky. The coordinates help to find the stars and earth.",
        ]);

        Assert.DoesNotContain("ofthe", keywords);
        Assert.Contains("stars", keywords);
    }

    [Fact]
    public void LessonKeywordExtractor_BuildTitle_SkipsCorruptStopwordsAndDuplicates()
    {
        var title = LessonKeywordExtractor.BuildTitle(
            ["stars", "ofthe", "star", "coordinates", "earth"],
            1,
            "Fundamental Astronomy");

        Assert.Equal("Stars Coordinates", title);
    }
}
