// <copyright file="BotCompanion.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// A server-side bot which became a companion of a character, and how close they got.
/// </summary>
/// <remarks>
/// It refers to the bot by its name instead of a reference, because the bot is a character of another
/// account, which is loaded and saved by its own context. When the bots are generated again, the
/// companion stays in the list until the player removes it.
/// </remarks>
public class BotCompanion
{
    /// <summary>
    /// Gets or sets the character name of the bot.
    /// </summary>
    public string BotName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the affinity, which grows with what they went through together.
    /// </summary>
    public int Affinity { get; set; }

    /// <summary>
    /// Gets or sets the UTC time at which the bot became a companion.
    /// </summary>
    public DateTime MetAt { get; set; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{this.BotName} ({this.Affinity})";
    }
}
