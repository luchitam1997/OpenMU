// <copyright file="BotCompanionLevel.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bots;

/// <summary>
/// How close a player and its bot companion are, by the affinity between them.
/// </summary>
public enum BotCompanionLevel
{
    /// <summary>They just met.</summary>
    Acquaintance,

    /// <summary>The bot comes when it's called, and follows orders.</summary>
    Companion,

    /// <summary>The bot leaves excellent and ancient gear which the player can wear to him.</summary>
    Comrade,

    /// <summary>The closest level.</summary>
    Soulmate,
}
