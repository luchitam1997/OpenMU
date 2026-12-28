// <copyright file="BotCompanionBook.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bots;

using MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// The bot companions of a player, which are saved with its character.
/// </summary>
/// <remarks>
/// Every access runs under the persistence lock of the player. The lock isn't reentrant, so these
/// methods must not be called from code which holds it, or which holds the lock of a bot.
/// </remarks>
internal static class BotCompanionBook
{
    /// <summary>
    /// Gets the companions of the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The names and affinities, the closest companion first.</returns>
    public static ValueTask<IReadOnlyList<(string BotName, int Affinity)>> GetAllAsync(Player player)
        => player.RunPersistenceExclusiveAsync<IReadOnlyList<(string BotName, int Affinity)>>(() =>
        {
            var companions = player.SelectedCharacter?.BotCompanions
                .OrderByDescending(companion => companion.Affinity)
                .ThenBy(companion => companion.MetAt)
                .Select(companion => (companion.BotName, companion.Affinity))
                .ToList() ?? [];
            return ValueTask.FromResult<IReadOnlyList<(string BotName, int Affinity)>>(companions);
        });

    /// <summary>
    /// Gets the affinity to a bot.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="botName">The name of the bot.</param>
    /// <returns>The affinity, or <c>null</c> when the bot is no companion of the player.</returns>
    public static ValueTask<int?> GetAffinityAsync(Player player, string botName)
        => player.RunPersistenceExclusiveAsync(() => ValueTask.FromResult(Find(player, botName)?.Affinity));

    /// <summary>
    /// Adds the bot to the companions, unless it's one already.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="botName">The name of the bot.</param>
    /// <param name="maximumCompanions">The maximum number of companions.</param>
    /// <returns>The affinity to the bot, <c>null</c> when there is no space for it; and whether it was added just now.</returns>
    public static ValueTask<(int? Affinity, bool IsNew)> MeetAsync(Player player, string botName, int maximumCompanions)
        => player.RunPersistenceExclusiveAsync<(int? Affinity, bool IsNew)>(() =>
        {
            if (Find(player, botName) is { } known)
            {
                return ValueTask.FromResult<(int? Affinity, bool IsNew)>((known.Affinity, false));
            }

            if (player.SelectedCharacter is not { } character || character.BotCompanions.Count >= maximumCompanions)
            {
                return ValueTask.FromResult<(int? Affinity, bool IsNew)>((null, false));
            }

            var companion = player.PersistenceContext.CreateNew<BotCompanion>();
            companion.BotName = botName;
            companion.MetAt = DateTime.UtcNow;
            character.BotCompanions.Add(companion);
            return ValueTask.FromResult<(int? Affinity, bool IsNew)>((0, true));
        });

    /// <summary>
    /// Changes the affinity to a bot, within 0 to <see cref="BotCompanionConfiguration.MaximumAffinity"/>.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="botName">The name of the bot.</param>
    /// <param name="change">The change.</param>
    /// <returns>The affinity before and after the change, or <c>null</c> when the bot is no companion of the player.</returns>
    public static ValueTask<(int Before, int After)?> ChangeAffinityAsync(Player player, string botName, int change)
        => player.RunPersistenceExclusiveAsync<(int Before, int After)?>(() =>
        {
            if (Find(player, botName) is not { } companion)
            {
                return ValueTask.FromResult<(int Before, int After)?>(null);
            }

            var before = companion.Affinity;
            companion.Affinity = Math.Clamp(before + change, 0, BotCompanionConfiguration.MaximumAffinity);
            return ValueTask.FromResult<(int Before, int After)?>((before, companion.Affinity));
        });

    /// <summary>
    /// Removes a bot from the companions.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="botName">The name of the bot.</param>
    /// <returns>The name of the removed bot, or <c>null</c> when it was no companion of the player.</returns>
    public static ValueTask<string?> RemoveAsync(Player player, string botName)
        => player.RunPersistenceExclusiveAsync<string?>(async () =>
        {
            if (Find(player, botName) is not { } companion)
            {
                return null;
            }

            var name = companion.BotName;
            player.SelectedCharacter!.BotCompanions.Remove(companion);
            await player.PersistenceContext.DeleteAsync(companion).ConfigureAwait(false);
            return name;
        });

    private static BotCompanion? Find(Player player, string botName)
        => player.SelectedCharacter?.BotCompanions.FirstOrDefault(companion => string.Equals(companion.BotName, botName, StringComparison.OrdinalIgnoreCase));
}
