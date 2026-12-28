// <copyright file="BotCompanionship.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bots;

using System.Threading;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// The running companionship of a bot with the player whose party it joined.
/// </summary>
/// <remarks>
/// The affinity is saved with the character of the player (see <see cref="BotCompanionBook"/>). This is
/// the copy the AI of the bot reads: it must not wait for the persistence lock of the player, because
/// it runs under the lock of the bot.
/// </remarks>
internal sealed class BotCompanionship
{
    private int _kills;

    private volatile int _affinity;

    private volatile StandingOrder _order = new(BotCompanionOrder.Fight, null, default);

    /// <summary>
    /// Initializes a new instance of the <see cref="BotCompanionship"/> class.
    /// </summary>
    /// <param name="ownerName">The name of the player's character.</param>
    /// <param name="affinity">The affinity.</param>
    public BotCompanionship(string ownerName, int affinity)
    {
        this.OwnerName = ownerName;
        this._affinity = affinity;
    }

    /// <summary>
    /// Gets the name of the player's character. A name instead of the player object, because a player
    /// who reconnects gets back into the party with a new object.
    /// </summary>
    public string OwnerName { get; }

    /// <summary>
    /// Gets or sets the affinity.
    /// </summary>
    public int Affinity
    {
        get => this._affinity;
        set => this._affinity = value;
    }

    /// <summary>
    /// Gets the current order: <see cref="BotCompanionOrder.Fight"/>, <see cref="BotCompanionOrder.Follow"/>
    /// or <see cref="BotCompanionOrder.Hold"/>.
    /// </summary>
    public BotCompanionOrder Order => this._order.Order;

    /// <summary>
    /// Gets a value indicating whether the bot may pick up valuable items at once.
    /// </summary>
    public bool MayLootFreely { get; private set; }

    /// <summary>
    /// Gets the companionship of the bot, if it's currently in the party of its human companion.
    /// </summary>
    /// <param name="bot">The bot.</param>
    /// <returns>The companionship, or <c>null</c> when the bot is on its own or the feature is switched off.</returns>
    public static BotCompanionship? GetActive(OfflinePlayer bot)
    {
        if (bot.Companionship is not { } companionship
            || bot.Party?.PartyMaster is not Player leader
            || leader is OfflinePlayer
            || leader.SelectedCharacter?.Name != companionship.OwnerName
            || BotCompanionPlugIn.GetConfiguration(bot.GameContext) is null)
        {
            return null;
        }

        return companionship;
    }

    /// <summary>
    /// Gives an order to the bot.
    /// </summary>
    /// <param name="order">The order.</param>
    /// <param name="map">The map on which the bot is.</param>
    /// <param name="position">The position of the bot.</param>
    public void Give(BotCompanionOrder order, GameMap? map, Point position)
    {
        if (order == BotCompanionOrder.Loot)
        {
            // It's no movement order, so the bot keeps doing what it was told before.
            this.MayLootFreely = true;
            return;
        }

        this._order = new StandingOrder(order, map, position);
    }

    /// <summary>
    /// Gets the place the bot was told to hold. The order ends when the leader or the bot is on another
    /// map, otherwise a forgotten bot would stay behind forever.
    /// </summary>
    /// <param name="map">The map on which the bot is.</param>
    /// <param name="leader">The party leader.</param>
    /// <returns>The place, or <c>null</c> when the bot doesn't hold one.</returns>
    public Point? GetHeldPosition(GameMap map, Player leader)
    {
        var order = this._order;
        if (order.Order != BotCompanionOrder.Hold)
        {
            return null;
        }

        if (!ReferenceEquals(order.Map, map) || !ReferenceEquals(leader.CurrentMap, map))
        {
            this._order = new StandingOrder(BotCompanionOrder.Fight, null, default);
            return null;
        }

        return order.Position;
    }

    /// <summary>
    /// Counts a kill of the party.
    /// </summary>
    /// <param name="killsPerAffinity">The number of kills which are worth one point of affinity; 0 to give none for kills.</param>
    /// <returns><c>true</c>, if a point of affinity is earned with this kill.</returns>
    public bool CountKill(int killsPerAffinity)
        => killsPerAffinity > 0 && Interlocked.Increment(ref this._kills) % killsPerAffinity == 0;

    private sealed record StandingOrder(BotCompanionOrder Order, GameMap? Map, Point Position);
}
