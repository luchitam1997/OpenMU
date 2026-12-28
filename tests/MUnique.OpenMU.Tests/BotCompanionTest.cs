// <copyright file="BotCompanionTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Threading;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Bots;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;
using NUnit.Framework;

/// <summary>
/// Tests for the companionship between a player and the bots (<see cref="BotCompanionPlugIn"/>).
/// </summary>
[TestFixture]
public class BotCompanionTest
{
    private const string BotName = "Aldor";

    private static readonly BotCompanionConfiguration Configuration = BotCompanionConfiguration.CreateDefault();

    /// <summary>
    /// The words of an order are recognized with and without diacritics, but only when the message has
    /// nothing else in it than names of bots.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="expected">The expected order.</param>
    [TestCase("theo", BotCompanionOrder.Follow)]
    [TestCase("Rút!", BotCompanionOrder.Follow)]
    [TestCase("danh", BotCompanionOrder.Fight)]
    [TestCase("ĐÁNH ĐI", BotCompanionOrder.Fight)]
    [TestCase("~Aldor, giữ chỗ", BotCompanionOrder.Hold)]
    [TestCase("nhat do aldor", BotCompanionOrder.Loot)]
    [TestCase("follow", BotCompanionOrder.Follow)]
    [TestCase("theo ai vậy", null)]
    [TestCase("i follow you", null)]
    [TestCase("Aldor", null)]
    public void ParsesOrders(string message, BotCompanionOrder? expected)
    {
        Assert.That(BotCompanionMessageParser.ParseOrder(message, [BotName, "Brena"], Configuration, out _), Is.EqualTo(expected));
    }

    /// <summary>
    /// An order names the bots it's meant for.
    /// </summary>
    [Test]
    public void OrderNamesTheBots()
    {
        BotCompanionMessageParser.ParseOrder("brena theo", [BotName, "Brena"], Configuration, out var names);
        Assert.That(names, Is.EqualTo(new[] { "Brena" }));

        BotCompanionMessageParser.ParseOrder("theo", [BotName, "Brena"], Configuration, out names);
        Assert.That(names, Is.Empty);
    }

    /// <summary>
    /// The words of a call are recognized with and without diacritics.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="expected">Whether it's a call.</param>
    [TestCase("đến đây", true)]
    [TestCase("den day!", true)]
    [TestCase("Aldor come", true)]
    [TestCase("come on, really?", false)]
    public void ParsesCalls(string message, bool expected)
    {
        Assert.That(BotCompanionMessageParser.IsCall(message, BotName, Configuration), Is.EqualTo(expected));
    }

    /// <summary>
    /// A bot which joins the party becomes a companion, once.
    /// </summary>
    [Test]
    public async ValueTask JoiningBotBecomesCompanionAsync()
    {
        var (owner, bot) = await CreatePartyAsync().ConfigureAwait(false);

        await BotCompanionPlugIn.StartCompanionshipAsync(bot, owner, Configuration).ConfigureAwait(false);
        await BotCompanionPlugIn.StartCompanionshipAsync(bot, owner, Configuration).ConfigureAwait(false);

        Assert.That(owner.SelectedCharacter!.BotCompanions.Select(c => c.BotName), Is.EqualTo(new[] { BotName }));
        Assert.That(BotCompanionship.GetActive(bot), Is.Not.Null);
    }

    /// <summary>
    /// Without space, the bot stays a normal party member.
    /// </summary>
    [Test]
    public async ValueTask FullListTakesNoMoreCompanionsAsync()
    {
        var (owner, bot) = await CreatePartyAsync().ConfigureAwait(false);
        var configuration = new BotCompanionConfiguration { MaximumCompanions = 1 };
        await BotCompanionBook.MeetAsync(owner, "Other", 1).ConfigureAwait(false);

        await BotCompanionPlugIn.StartCompanionshipAsync(bot, owner, configuration).ConfigureAwait(false);

        Assert.That(owner.SelectedCharacter!.BotCompanions.Select(c => c.BotName), Is.EqualTo(new[] { "Other" }));
        Assert.That(BotCompanionship.GetActive(bot), Is.Null);
    }

    /// <summary>
    /// The affinity is saved at the character, seen by the bot, and stays within its limits.
    /// </summary>
    [Test]
    public async ValueTask AffinityStaysWithinLimitsAsync()
    {
        var (owner, bot) = await CreateCompanionAsync(0).ConfigureAwait(false);
        var companion = owner.SelectedCharacter!.BotCompanions.Single();

        await BotCompanionPlugIn.ChangeAffinityAsync(owner, bot, 30, Configuration).ConfigureAwait(false);
        Assert.That(companion.Affinity, Is.EqualTo(30));
        Assert.That(bot.Companionship!.Affinity, Is.EqualTo(30));

        await BotCompanionPlugIn.ChangeAffinityAsync(owner, bot, 200, Configuration).ConfigureAwait(false);
        Assert.That(companion.Affinity, Is.EqualTo(100));

        await BotCompanionPlugIn.ChangeAffinityAsync(owner, bot, -500, Configuration).ConfigureAwait(false);
        Assert.That(companion.Affinity, Is.Zero);
    }

    /// <summary>
    /// A removed companion is gone, whatever case its name is written in.
    /// </summary>
    [Test]
    public async ValueTask RemovesCompanionAsync()
    {
        var (owner, _) = await CreateCompanionAsync(10).ConfigureAwait(false);

        Assert.That(await BotCompanionBook.RemoveAsync(owner, "ALDOR").ConfigureAwait(false), Is.EqualTo(BotName));
        Assert.That(await BotCompanionBook.RemoveAsync(owner, BotName).ConfigureAwait(false), Is.Null);
        Assert.That(owner.SelectedCharacter!.BotCompanions, Is.Empty);
    }

    /// <summary>
    /// Only every n-th kill gives affinity.
    /// </summary>
    [Test]
    public void CountsKills()
    {
        var companionship = new BotCompanionship("Owner", 0);
        Assert.That(Enumerable.Range(0, 7).Count(_ => companionship.CountKill(3)), Is.EqualTo(2));
        Assert.That(companionship.CountKill(0), Is.False);
    }

    /// <summary>
    /// A close companion comes when it's called; a bot which hardly knows the player doesn't.
    /// </summary>
    /// <param name="affinity">The affinity.</param>
    /// <param name="comes">Whether the bot comes.</param>
    [TestCase(19, false)]
    [TestCase(20, true)]
    public async ValueTask CalledCompanionComesAsync(int affinity, bool comes)
    {
        var (owner, bot) = await CreateCompanionAsync(affinity).ConfigureAwait(false);
        await bot.Party!.KickMySelfAsync(bot).ConfigureAwait(false);

        await BotCompanionPlugIn.AnswerCallAsync(bot, owner, Configuration).ConfigureAwait(false);

        Assert.That(bot.PendingPartyInvite?.Requester, Is.EqualTo(comes ? owner : null));
    }

    /// <summary>
    /// An order in the party chat reaches the companions which are close enough.
    /// </summary>
    /// <param name="affinity">The affinity.</param>
    /// <param name="expected">The expected order of the bot after the message.</param>
    [TestCase(19, BotCompanionOrder.Fight)]
    [TestCase(20, BotCompanionOrder.Follow)]
    public async ValueTask PartyChatGivesOrderAsync(int affinity, BotCompanionOrder expected)
    {
        var (owner, bot) = await CreateCompanionAsync(affinity).ConfigureAwait(false);
        var plugIn = owner.GameContext.FeaturePlugIns.GetPlugIn<BotCompanionPlugIn>()!;

        await plugIn.ChatMessageSentAsync(owner, "theo", ChatMessageType.Party, null).ConfigureAwait(false);

        Assert.That(bot.Companionship!.Order, Is.EqualTo(expected));
    }

    /// <summary>
    /// An order doesn't outlive the party with the player.
    /// </summary>
    [Test]
    public async ValueTask OrderEndsWithThePartyAsync()
    {
        var (_, bot) = await CreateCompanionAsync(50).ConfigureAwait(false);
        bot.Companionship!.Give(BotCompanionOrder.Follow, bot.CurrentMap, bot.Position);
        Assert.That(BotCompanionship.GetActive(bot)?.Order, Is.EqualTo(BotCompanionOrder.Follow));

        await bot.Party!.KickMySelfAsync(bot).ConfigureAwait(false);

        Assert.That(BotCompanionship.GetActive(bot), Is.Null);
    }

    /// <summary>
    /// A bot which holds a place walks back to it, not to its leader.
    /// </summary>
    [Test]
    public async ValueTask HoldingBotReturnsToItsPlaceAsync()
    {
        var (owner, bot) = await CreateCompanionAsync(50).ConfigureAwait(false);
        var map = PutOnOpenMap(new Point(30, 10), bot, owner);
        bot.Companionship!.Give(BotCompanionOrder.Hold, map, new Point(10, 10));
        var held = bot.Companionship.GetHeldPosition(map, owner);
        Assert.That(held, Is.EqualTo(new Point(10, 10)));

        await new BotNavigator(bot).HoldPositionAsync(map, held!.Value, CancellationToken.None).ConfigureAwait(false);

        Assert.That(bot.IsWalking, Is.True);
        Assert.That(bot.WalkTarget.X, Is.LessThan(30));
        Assert.That(bot.HuntingOrigin, Is.EqualTo(new Point(10, 10)));
    }

    /// <summary>
    /// The bot stops holding its place when the player leaves the map.
    /// </summary>
    [Test]
    public async ValueTask HoldEndsWhenTheLeaderLeavesTheMapAsync()
    {
        var (owner, bot) = await CreateCompanionAsync(50).ConfigureAwait(false);
        var map = PutOnOpenMap(new Point(10, 10), bot, owner);
        bot.Companionship!.Give(BotCompanionOrder.Hold, map, bot.Position);

        PutOnOpenMap(new Point(10, 10), owner);

        Assert.That(bot.Companionship.GetHeldPosition(map, owner), Is.Null);
        Assert.That(bot.Companionship.Order, Is.EqualTo(BotCompanionOrder.Fight));
    }

    /// <summary>
    /// A bot leaves a fresh jewel to the player, unless he allowed it to loot.
    /// </summary>
    /// <param name="mayLoot">Whether the player told the bot to loot.</param>
    [TestCase(false)]
    [TestCase(true)]
    public async ValueTask LeavesFreshJewelToThePlayerAsync(bool mayLoot)
    {
        var (owner, bot) = await CreateCompanionAsync(50).ConfigureAwait(false);
        var map = PutOnOpenMap(new Point(10, 10), bot, owner);
        if (mayLoot)
        {
            bot.Companionship!.Give(BotCompanionOrder.Loot, map, bot.Position);
        }

        var definition = new MUnique.OpenMU.Persistence.BasicModel.ItemDefinition
        {
            Group = 14,
            Number = 13,
            Width = 1,
            Height = 1,
            Durability = 1,
        };
        var jewel = new MUnique.OpenMU.Persistence.BasicModel.Item { Definition = definition, Durability = 1 };
        var drop = new DroppedItem(jewel, new Point(10, 10), map, owner);
        await map.AddAsync(drop).ConfigureAwait(false);

        await new ItemPickupHandler(bot, new BotMuHelperSettings()).PickupItemsAsync().ConfigureAwait(false);

        Assert.That(bot.Inventory!.Items.Contains(jewel), Is.EqualTo(mayLoot));
    }

    private static async ValueTask<(Player Owner, OfflinePlayer Bot)> CreateCompanionAsync(int affinity)
    {
        var (owner, bot) = await CreatePartyAsync().ConfigureAwait(false);
        await BotCompanionPlugIn.StartCompanionshipAsync(bot, owner, Configuration).ConfigureAwait(false);
        await BotCompanionPlugIn.ChangeAffinityAsync(owner, bot, affinity, Configuration).ConfigureAwait(false);
        return (owner, bot);
    }

    private static async ValueTask<(Player Owner, OfflinePlayer Bot)> CreatePartyAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext([new PlugInConfiguration { TypeId = typeof(BotCompanionPlugIn).GUID, IsActive = true }]);
        gameContext.FeaturePlugIns.GetPlugIn<BotCompanionPlugIn>()!.Configuration = Configuration;

        var owner = await PlayerTestHelper.CreatePlayerAsync(gameContext).ConfigureAwait(false);
        owner.SelectedCharacter!.Name = "Owner";
        var bot = await PlayerTestHelper.CreateOfflineLevelingPlayerAsync(gameContext).ConfigureAwait(false);
        bot.SelectedCharacter!.Name = BotName;
        bot.Account!.IsBot = true;

        var party = gameContext.PartyManager.CreateParty();
        await party.AddAsync(owner).ConfigureAwait(false);
        await party.AddAsync(bot).ConfigureAwait(false);
        return (owner, bot);
    }

    private static GameMap PutOnOpenMap(Point position, params Player[] players)
    {
        var definition = new MUnique.OpenMU.Persistence.BasicModel.GameMapDefinition
        {
            Id = Guid.NewGuid(),
            Number = 0,
            TerrainData = new byte[ushort.MaxValue + 3],
        };
        var map = new GameMap(definition, TimeSpan.FromMinutes(1), 8);
        foreach (var player in players)
        {
            player.SetCurrentMapSilently(map);
            player.Position = position;
        }

        return map;
    }
}
