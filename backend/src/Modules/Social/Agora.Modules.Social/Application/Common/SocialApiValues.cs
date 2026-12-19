using Agora.Modules.Social.Domain;

namespace Agora.Modules.Social.Application.Common;

public static class SocialApiValues
{
    public static string ToApiValue(SocialAuthorType value) => value switch
    {
        SocialAuthorType.User => "user",
        SocialAuthorType.Character => "character",
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };

    public static bool TryParseAuthorType(string? value, out SocialAuthorType result)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "user":
                result = SocialAuthorType.User;
                return true;
            case "character":
                result = SocialAuthorType.Character;
                return true;
            default:
                result = default;
                return false;
        }
    }

    public static string ToApiValue(SocialPostVisibility value) => value switch
    {
        SocialPostVisibility.Public => "public",
        SocialPostVisibility.Followers => "followers",
        SocialPostVisibility.Private => "private",
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };

    public static bool TryParseVisibility(string? value, out SocialPostVisibility result)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "public":
                result = SocialPostVisibility.Public;
                return true;
            case "followers":
                result = SocialPostVisibility.Followers;
                return true;
            default:
                result = default;
                return false;
        }
    }

    public static string ToApiValue(SocialReactionType value) => value switch
    {
        SocialReactionType.Like => "like",
        SocialReactionType.Love => "love",
        SocialReactionType.Curious => "curious",
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };

    public static bool TryParseReaction(string? value, out SocialReactionType result)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "like":
                result = SocialReactionType.Like;
                return true;
            case "love":
                result = SocialReactionType.Love;
                return true;
            case "curious":
                result = SocialReactionType.Curious;
                return true;
            default:
                result = default;
                return false;
        }
    }

    public static string ToApiValue(SocialFeedbackSignal value) => value switch
    {
        SocialFeedbackSignal.NotInterested => "not-interested",
        SocialFeedbackSignal.TooEasy => "too-easy",
        SocialFeedbackSignal.TooHard => "too-hard",
        SocialFeedbackSignal.LearnMore => "learn-more",
        _ => throw new ArgumentOutOfRangeException(nameof(value)),
    };

    public static bool TryParseFeedback(string? value, out SocialFeedbackSignal result)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "not-interested":
                result = SocialFeedbackSignal.NotInterested;
                return true;
            case "too-easy":
                result = SocialFeedbackSignal.TooEasy;
                return true;
            case "too-hard":
                result = SocialFeedbackSignal.TooHard;
                return true;
            case "learn-more":
                result = SocialFeedbackSignal.LearnMore;
                return true;
            default:
                result = default;
                return false;
        }
    }

    public static string NormalizeTopic(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim().TrimStart('#').Trim();
        var decomposed = trimmed.Normalize(System.Text.NormalizationForm.FormD);
        var builder = new System.Text.StringBuilder(decomposed.Length);
        var lastWasDash = false;
        foreach (var character in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) ==
                System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lowered = char.ToLowerInvariant(character);
            if (char.IsLetterOrDigit(lowered))
            {
                builder.Append(lowered);
                lastWasDash = false;
            }
            else if (char.IsWhiteSpace(lowered) || lowered is '-' or '_')
            {
                if (!lastWasDash && builder.Length > 0)
                {
                    builder.Append('-');
                    lastWasDash = true;
                }
            }
        }

        var normalized = builder.ToString().Trim('-');
        return normalized.Length > 30 ? normalized[..30].TrimEnd('-') : normalized;
    }
}
