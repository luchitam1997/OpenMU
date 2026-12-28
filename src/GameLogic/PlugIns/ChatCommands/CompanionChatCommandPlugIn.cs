// <copyright file="CompanionChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Bots;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lists the bot companions of the character, or removes one of them.
/// </summary>
/// <remarks>See <see cref="BotCompanionPlugIn"/>.</remarks>
[Guid("D58AB904-6763-40E1-896C-A72BBAA1607B")]
[PlugIn]
[Display(Name = nameof(PlugInResources.CompanionChatCommandPlugIn_Name), Description = nameof(PlugInResources.CompanionChatCommandPlugIn_Description), ResourceType = typeof(PlugInResources))]
[ChatCommandHelp(Command, typeof(CompanionChatCommandPlugIn.Arguments), CharacterStatus.Normal)]
public class CompanionChatCommandPlugIn : ChatCommandPlugInBase<CompanionChatCommandPlugIn.Arguments>
{
    /// <summary>
    /// The command.
    /// </summary>
    internal const string Command = "/companion";

    private const string RemoveAction = "remove";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player player, Arguments arguments)
    {
        if (BotCompanionPlugIn.GetConfiguration(player.GameContext) is not { } configuration)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionsDisabled)).ConfigureAwait(false);
        }
        else if (string.IsNullOrEmpty(arguments.Action))
        {
            await ListAsync(player, configuration).ConfigureAwait(false);
        }
        else if (arguments.Action.Equals(RemoveAction, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(arguments.Name))
        {
            await RemoveAsync(player, arguments.Name).ConfigureAwait(false);
        }
        else
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionUsage)).ConfigureAwait(false);
        }
    }

    private static async ValueTask ListAsync(Player player, BotCompanionConfiguration configuration)
    {
        var companions = await BotCompanionBook.GetAllAsync(player).ConfigureAwait(false);
        if (companions.Count == 0)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionsEmpty)).ConfigureAwait(false);
            return;
        }

        foreach (var (botName, affinity) in companions)
        {
            var levelName = BotCompanionPlugIn.GetLevelName(player, configuration.GetLevel(affinity));
            var bot = player.GameContext.GetPlayerByCharacterName(botName);
            if (bot?.CurrentMap is { } map)
            {
                var mapName = map.Definition.Name.GetTranslation(player.Culture) ?? string.Empty;
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionOnline), botName, levelName, affinity, mapName).ConfigureAwait(false);
            }
            else
            {
                await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionOffline), botName, levelName, affinity).ConfigureAwait(false);
            }
        }
    }

    private static async ValueTask RemoveAsync(Player player, string name)
    {
        if (await BotCompanionBook.RemoveAsync(player, name).ConfigureAwait(false) is not { } removedName)
        {
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionUnknown), name).ConfigureAwait(false);
            return;
        }

        if (player.GameContext.GetPlayerByCharacterName(removedName) is OfflinePlayer bot
            && bot.Companionship?.OwnerName == player.SelectedCharacter?.Name)
        {
            bot.Companionship = null;
        }

        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.BotCompanionRemoved), removedName).ConfigureAwait(false);
    }

    /// <summary>
    /// The arguments of the command.
    /// </summary>
    public class Arguments : ArgumentsBase
    {
        /// <summary>
        /// Gets or sets what to do, "remove". Without it, the companions are listed.
        /// </summary>
        [Argument("action", false)]
        public string? Action { get; set; }

        /// <summary>
        /// Gets or sets the name of the companion.
        /// </summary>
        [Argument("name", false)]
        public string? Name { get; set; }
    }
}
