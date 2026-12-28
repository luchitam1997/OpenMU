// <copyright file="BotCompanionOrder.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bots;

/// <summary>
/// What a player told its bot companion to do.
/// </summary>
public enum BotCompanionOrder
{
    /// <summary>The bot follows the player and fights what is near him, like any bot in a party.</summary>
    Fight,

    /// <summary>The bot stays next to the player and doesn't attack.</summary>
    Follow,

    /// <summary>The bot stays at the place where it got the order and fights what is near it.</summary>
    Hold,

    /// <summary>The bot may pick up valuable items at once, without leaving them to the player first.</summary>
    Loot,
}
