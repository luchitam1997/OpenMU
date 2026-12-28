// <copyright file="BotCompanionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bots;

using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.MiniGames;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Turns bots into lasting companions: a bot which joins the party of a player is remembered with the
/// player's character, gets closer to him by hunting together, comes when it's called with a whisper,
/// and follows orders in the party chat.
/// </summary>
/// <remarks>
/// The plugin points are called from the game logic, partly under the persistence lock of a player or a
/// bot. Everything which needs the lock of the player therefore runs in the background.
/// </remarks>
[PlugIn]
[Display(Name = nameof(PlugInResources.BotCompanionPlugIn_Name), Description = nameof(PlugInResources.BotCompanionPlugIn_Description), ResourceType = typeof(PlugInResources))]
[Guid("16896751-B3BE-4A39-BA06-AC7B949DBDB7")]
public class BotCompanionPlugIn
    : IFeaturePlugIn,
    IBotPartyJoinedPlugIn,
    IAttackableGotKilledPlugIn,
    IMiniGameEndedPlugIn,
    IWhisperMessageReceivedPlugIn,
    IChatMessageSentPlugIn,
    ISupportCustomConfiguration<BotCompanionConfiguration>,
    ISupportDefaultCustomConfiguration,
    IDisabledByDefault
{
    /// <summary>
    /// The bounds of the time a bot takes to answer, so it doesn't answer in the same moment.
    /// </summary>
    private static readonly (int Min, int Max) AnswerDelayMilliseconds = (1000, 2500);

    /// <inheritdoc />
    public BotCompanionConfiguration? Configuration { get; set; }

    /// <summary>
    /// Gets the configuration of the plugin of the given game context.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The configuration, or <c>null</c> when the plugin isn't active.</returns>
    public static BotCompanionConfiguration? GetConfiguration(IGameContext gameContext)
        => gameContext.FeaturePlugIns.GetPlugIn<BotCompanionPlugIn>()?.Configuration;

    /// <inheritdoc />
    public object CreateDefaultConfig() => BotCompanionConfiguration.CreateDefault();

    /// <inheritdoc />
    public void BotJoinedParty(Player bot, Player inviter)
    {
        if (this.Configuration is { } configuration && bot is OfflinePlayer offlineBot && inviter is not OfflinePlayer)
        {
            RunInBackground(bot.GameContext, () => StartCompanionshipAsync(offlineBot, inviter, configuration));
        }
    }

    /// <inheritdoc />
    public ValueTask AttackableGotKilledAsync(IAttackable killed, IAttacker? killer)
    {
        if (this.Configuration is not { } configuration)
        {
            return ValueTask.CompletedTask;
        }

        if (killed is OfflinePlayer deadBot)
        {
            // Dying is a part of the events, so only a death outside of them counts.
            if (deadBot.CurrentMiniGame is null && deadBot.Party?.PartyMaster is Player leader)
            {
                ChangeAffinityLater(leader, deadBot, -configuration.DeathAffinityLoss, configuration);
            }

            return ValueTask.CompletedTask;
        }

        if (killed is not Monster { SummonedBy: null } monster
            || killer.GetResponsiblePlayer()?.Party is not { PartyMaster: Player owner and not OfflinePlayer } party
            || !ReferenceEquals(owner.CurrentMap, monster.CurrentMap))
        {
            return ValueTask.CompletedTask;
        }

        var isBoss = IsBoss(monster.Definition.Number, configuration);
        foreach (var bot in party.PartyList.OfType<OfflinePlayer>())
        {
            if (!ReferenceEquals(bot.CurrentMap, monster.CurrentMap) || BotCompanionship.GetActive(bot) is not { } companionship)
            {
                continue;
            }

            if (isBoss)
            {
                ChangeAffinityLater(owner, bot, configuration.BossAffinity, configuration);
            }
            else if (companionship.CountKill(configuration.KillsPerAffinity))
            {
                ChangeAffinityLater(owner, bot, 1, configuration);
            }
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask MiniGameEndedAsync(MiniGameContext miniGame, Player? winner, IReadOnlyCollection<Player> finishers)
    {
        if (this.Configuration is { } configuration)
        {
            foreach (var bot in finishers.OfType<OfflinePlayer>())
            {
                if (bot.Party?.PartyMaster is Player owner && finishers.Contains(owner))
                {
                    ChangeAffinityLater(owner, bot, configuration.EventAffinity, configuration);
                }
            }
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public void WhisperMessageReceived(Player sender, Player receiver, string message, CancelEventArgs cancelEventArgs)
    {
        if (this.Configuration is { } configuration && receiver is OfflinePlayer bot && this.IsCall(sender, receiver, message))
        {
            RunInBackground(sender.GameContext, () => AnswerCallAsync(bot, sender, configuration));
        }
    }

    /// <inheritdoc />
    public ValueTask ChatMessageSentAsync(Player sender, string message, ChatMessageType messageType, Player? receiver)
    {
        if (messageType == ChatMessageType.Party && this.Configuration is { } configuration)
        {
            this.TakeOrder(sender, message, configuration);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Adds the bot to the companions of the player, and starts the companionship.
    /// </summary>
    /// <param name="bot">The bot.</param>
    /// <param name="owner">The player.</param>
    /// <param name="configuration">The configuration.</param>
    internal static async ValueTask StartCompanionshipAsync(OfflinePlayer bot, Player owner, BotCompanionConfiguration configuration)
    {
        if (owner.SelectedCharacter?.Name is not { } ownerName)
        {
            return;
        }

        var (affinity, isNew) = await BotCompanionBook.MeetAsync(owner, bot.Name, configuration.MaximumCompanions).ConfigureAwait(false);
        if (affinity is null)
        {
            bot.Companionship = null;
            await owner.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionsFull), bot.Name, configuration.MaximumCompanions).ConfigureAwait(false);
            return;
        }

        bot.Companionship = new BotCompanionship(ownerName, affinity.Value);
        if (isNew)
        {
            await owner.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionAdded), bot.Name).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Changes the affinity between the player and the bot, and tells the player about a new level.
    /// </summary>
    /// <param name="owner">The player.</param>
    /// <param name="bot">The bot.</param>
    /// <param name="change">The change.</param>
    /// <param name="configuration">The configuration.</param>
    internal static async ValueTask ChangeAffinityAsync(Player owner, OfflinePlayer bot, int change, BotCompanionConfiguration configuration)
    {
        if (BotCompanionship.GetActive(bot) is not { } companionship
            || await BotCompanionBook.ChangeAffinityAsync(owner, bot.Name, change).ConfigureAwait(false) is not { } affinity)
        {
            return;
        }

        companionship.Affinity = affinity.After;
        var level = configuration.GetLevel(affinity.After);
        if (level <= configuration.GetLevel(affinity.Before))
        {
            return;
        }

        await owner.ShowLocalizedGoldenMessageAsync(nameof(PlayerMessage.BotCompanionLevelReached), bot.Name, GetLevelName(owner, level)).ConfigureAwait(false);
        await SayInPartyAsync(bot, owner, configuration.CloserLines).ConfigureAwait(false);
    }

    /// <summary>
    /// Lets the called bot join the party of the player, or answer why it doesn't.
    /// </summary>
    /// <param name="bot">The bot.</param>
    /// <param name="caller">The player.</param>
    /// <param name="configuration">The configuration.</param>
    internal static async ValueTask AnswerCallAsync(OfflinePlayer bot, Player caller, BotCompanionConfiguration configuration)
    {
        if (await BotCompanionBook.GetAffinityAsync(caller, bot.Name).ConfigureAwait(false) is not { } affinity
            || configuration.GetLevel(affinity) < BotCompanionLevel.Companion)
        {
            await WhisperAsync(bot, caller, configuration.StrangerLines).ConfigureAwait(false);
            return;
        }

        if (caller.Party is { } party)
        {
            if (ReferenceEquals(bot.Party, party))
            {
                await caller.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionAlreadyInParty), bot.Name).ConfigureAwait(false);
                return;
            }

            if (!Equals(party.PartyMaster, caller))
            {
                await caller.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionNeedsPartyMaster)).ConfigureAwait(false);
                return;
            }

            if (party.PartyList.Count >= party.MaxPartySize)
            {
                await caller.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionPartyFull), bot.Name).ConfigureAwait(false);
                return;
            }
        }

        var isComing = bot.IsAlive && await BotPartyHandler.TryScheduleAcceptAsync(bot, caller).ConfigureAwait(false);
        await WhisperAsync(bot, caller, isComing ? configuration.ComingLines : configuration.BusyLines).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the name of the level in the language of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="level">The level.</param>
    /// <returns>The name.</returns>
    internal static string GetLevelName(Player player, BotCompanionLevel level)
        => player.GetLocalizedMessage(level switch
        {
            BotCompanionLevel.Soulmate => nameof(PlayerMessage.BotCompanionLevelSoulmate),
            BotCompanionLevel.Comrade => nameof(PlayerMessage.BotCompanionLevelComrade),
            BotCompanionLevel.Companion => nameof(PlayerMessage.BotCompanionLevelCompanion),
            _ => nameof(PlayerMessage.BotCompanionLevelAcquaintance),
        });

    /// <summary>
    /// Determines whether this plugin answers the whisper, so the small talk of the bots leaves it alone.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="receiver">The receiver.</param>
    /// <param name="message">The message.</param>
    /// <returns><c>true</c>, if the message calls the receiving bot.</returns>
    internal bool IsCall(Player sender, Player receiver, string message)
    {
        return this.Configuration is { } configuration
               && sender is not OfflinePlayer
               && receiver is OfflinePlayer { Account.IsBot: true }
               && BotCompanionMessageParser.IsCall(message, receiver.Name, configuration);
    }

    /// <summary>
    /// Determines whether this plugin answers the party message, so the small talk of the bots leaves it alone.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="message">The message.</param>
    /// <returns><c>true</c>, if the message is an order.</returns>
    internal bool IsOrder(Player sender, string message)
    {
        return this.Configuration is { } configuration
               && GetCommandedBots(sender) is { Count: > 0 } bots
               && BotCompanionMessageParser.ParseOrder(message, bots.Select(bot => bot.Name), configuration, out _) is not null;
    }

    /// <summary>
    /// Gets the bots which take orders from the player: those of the party he leads.
    /// </summary>
    private static List<OfflinePlayer> GetCommandedBots(Player sender)
    {
        return sender is not OfflinePlayer && sender.Party is { } party && Equals(party.PartyMaster, sender)
            ? party.PartyList.OfType<OfflinePlayer>().Where(bot => bot.Account?.IsBot == true).ToList()
            : [];
    }

    private static bool IsBoss(short monsterNumber, BotCompanionConfiguration configuration)
        => (configuration.BossMonsterNumbers ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(text => short.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number == monsterNumber);

    private static void ChangeAffinityLater(Player owner, OfflinePlayer bot, int change, BotCompanionConfiguration configuration)
    {
        if (change != 0 && owner is not OfflinePlayer)
        {
            RunInBackground(owner.GameContext, () => ChangeAffinityAsync(owner, bot, change, configuration));
        }
    }

    private static ValueTask WhisperAsync(Player bot, Player receiver, ICollection<BotChatLine> lines)
        => PickLine(lines) is { } line
            ? BotChatSpeaker.WhisperAsync(bot, receiver, line.Text, CreateValues(receiver), gesture: line.Gesture)
            : ValueTask.CompletedTask;

    private static ValueTask SayInPartyAsync(Player bot, Player owner, ICollection<BotChatLine> lines)
        => bot.Party is { } party && PickLine(lines) is { } line
            ? BotChatSpeaker.PartySayAsync(bot, party, line.Text, CreateValues(owner), gesture: line.Gesture, toward: owner)
            : ValueTask.CompletedTask;

    private static BotChatLine? PickLine(ICollection<BotChatLine> lines)
        => lines.Count > 0 ? lines.ElementAt(Rand.NextInt(0, lines.Count)) : null;

    private static Dictionary<string, Func<CultureInfo, string>> CreateValues(Player player)
    {
        var name = player.SelectedCharacter?.Name ?? string.Empty;
        return new Dictionary<string, Func<CultureInfo, string>> { ["player"] = _ => name };
    }

    private static async ValueTask AnswerLaterAsync(Func<ValueTask> answer)
    {
        await Task.Delay(Rand.NextInt(AnswerDelayMilliseconds.Min, AnswerDelayMilliseconds.Max)).ConfigureAwait(false);
        await answer().ConfigureAwait(false);
    }

    private static void RunInBackground(IGameContext gameContext, Func<ValueTask> action)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                gameContext.LoggerFactory.CreateLogger<BotCompanionPlugIn>().LogError(ex, "Error in the bot companions.");
            }
        });
    }

    /// <summary>
    /// Gives an order of the party chat to the bots it's meant for. One of them answers.
    /// </summary>
    private void TakeOrder(Player sender, string message, BotCompanionConfiguration configuration)
    {
        var bots = GetCommandedBots(sender);
        if (bots.Count == 0
            || BotCompanionMessageParser.ParseOrder(message, bots.Select(bot => bot.Name), configuration, out var mentionedNames) is not { } order)
        {
            return;
        }

        var addressed = mentionedNames.Count > 0 ? bots.Where(bot => mentionedNames.Contains(bot.Name)).ToList() : bots;
        var followers = new List<OfflinePlayer>();
        foreach (var bot in addressed)
        {
            if (BotCompanionship.GetActive(bot) is { } companionship
                && configuration.GetLevel(companionship.Affinity) >= BotCompanionLevel.Companion)
            {
                companionship.Give(order, bot.CurrentMap, bot.Position);
                followers.Add(bot);
            }
        }

        var speaker = followers.Count > 0 ? followers[Rand.NextInt(0, followers.Count)] : addressed[0];
        var lines = followers.Count > 0 ? configuration.OrderLines : configuration.StrangerLines;
        RunInBackground(sender.GameContext, () => AnswerLaterAsync(() => SayInPartyAsync(speaker, sender, lines)));
    }
}
