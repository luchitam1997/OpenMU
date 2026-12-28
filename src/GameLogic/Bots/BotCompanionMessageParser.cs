// <copyright file="BotCompanionMessageParser.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bots;

using System.Globalization;

/// <summary>
/// Reads what a player tells its bot companions.
/// </summary>
/// <remarks>
/// A message is only an order when it consists of nothing else than the words of the order and names of
/// bots, so that "I follow you" or "đánh đi đâu vậy" stay normal chat. Diacritics are ignored, because
/// many players type Vietnamese without them.
/// </remarks>
internal static class BotCompanionMessageParser
{
    /// <summary>
    /// Determines whether the message calls the bot over.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="botName">The name of the bot.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns><c>true</c>, if the bot is called.</returns>
    public static bool IsCall(string message, string botName, BotCompanionConfiguration configuration)
        => IsOneOf(RemoveNames(message, [botName], out _), configuration.CallWords);

    /// <summary>
    /// Reads an order from a message in the party chat.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="botNames">The names of the bots in the party.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="mentionedNames">The names of the bots the message mentions; none, when it's meant for all.</param>
    /// <returns>The order, or <c>null</c> when the message is none.</returns>
    public static BotCompanionOrder? ParseOrder(string message, IEnumerable<string> botNames, BotCompanionConfiguration configuration, out IReadOnlyList<string> mentionedNames)
    {
        var text = RemoveNames(message, botNames, out mentionedNames);
        if (IsOneOf(text, configuration.FollowWords))
        {
            return BotCompanionOrder.Follow;
        }

        if (IsOneOf(text, configuration.FightWords))
        {
            return BotCompanionOrder.Fight;
        }

        if (IsOneOf(text, configuration.HoldWords))
        {
            return BotCompanionOrder.Hold;
        }

        return IsOneOf(text, configuration.LootWords) ? BotCompanionOrder.Loot : null;
    }

    /// <summary>
    /// Brings a text into the form in which texts are compared: lower case letters without diacritics,
    /// with one space between the words.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The normalized text.</returns>
    public static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (!char.IsLetterOrDigit(character))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            // The Vietnamese d with stroke is a letter of its own, which isn't decomposed.
            var lower = char.ToLowerInvariant(character);
            builder.Append(lower == '\u0111' ? 'd' : lower);
        }

        return builder.ToString();
    }

    private static string RemoveNames(string message, IEnumerable<string> names, out IReadOnlyList<string> mentionedNames)
    {
        var mentioned = new List<string>();
        var text = $" {Normalize(message)} ";
        foreach (var name in names)
        {
            var normalizedName = Normalize(name);
            if (normalizedName.Length > 0 && text.Contains($" {normalizedName} ", StringComparison.Ordinal))
            {
                mentioned.Add(name);
                text = text.Replace($" {normalizedName} ", " ", StringComparison.Ordinal);
            }
        }

        mentionedNames = mentioned;
        return text.Trim();
    }

    private static bool IsOneOf(string text, string? words)
        => text.Length > 0
           && (words ?? string.Empty)
               .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
               .Any(word => Normalize(word) == text);
}
