// <copyright file="BotCompanionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.Bots;

using System.Globalization;
using MUnique.OpenMU.DataModel.Composition;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Configuration of the <see cref="BotCompanionPlugIn"/>.
/// </summary>
public class BotCompanionConfiguration
{
    /// <summary>
    /// The highest possible affinity.
    /// </summary>
    internal const int MaximumAffinity = 100;

    /// <summary>
    /// Gets or sets how many bot companions a character can have.
    /// </summary>
    [Range(0, 100)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_MaximumCompanions_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_MaximumCompanions_Description))]
    public int MaximumCompanions { get; set; } = 8;

    /// <summary>
    /// Gets or sets how many monsters the party has to kill for one point of affinity; 0 to give none for kills.
    /// </summary>
    [Range(0, 100000)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_KillsPerAffinity_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_KillsPerAffinity_Description))]
    public int KillsPerAffinity { get; set; } = 40;

    /// <summary>
    /// Gets or sets the affinity for a killed boss (see <see cref="BossMonsterNumbers"/>).
    /// </summary>
    [Range(0, 100)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_BossAffinity_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_BossAffinity_Description))]
    public int BossAffinity { get; set; } = 3;

    /// <summary>
    /// Gets or sets the comma-separated numbers of the monsters which count as boss - by default the
    /// golden monsters, the Red Dragon and the White Wizard of the invasions.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_BossMonsterNumbers_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_BossMonsterNumbers_Description))]
    public string BossMonsterNumbers { get; set; } = new BotChatConfiguration().NotableMonsterNumbers;

    /// <summary>
    /// Gets or sets the affinity for a mini game the player and the bot finished together.
    /// </summary>
    [Range(0, 100)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_EventAffinity_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_EventAffinity_Description))]
    public int EventAffinity { get; set; } = 3;

    /// <summary>
    /// Gets or sets the affinity which is lost when the bot dies in the party of the player, outside of a mini game.
    /// </summary>
    [Range(0, 100)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_DeathAffinityLoss_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_DeathAffinityLoss_Description))]
    public int DeathAffinityLoss { get; set; } = 1;

    /// <summary>
    /// Gets or sets the affinity from which on the bot comes when it's called, and follows orders.
    /// </summary>
    [Range(0, 100)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_CompanionAffinity_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_CompanionAffinity_Description))]
    public int CompanionAffinity { get; set; } = 20;

    /// <summary>
    /// Gets or sets the affinity from which on the bot leaves excellent and ancient gear which the player can wear to him.
    /// </summary>
    [Range(0, 100)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_ComradeAffinity_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_ComradeAffinity_Description))]
    public int ComradeAffinity { get; set; } = 50;

    /// <summary>
    /// Gets or sets the affinity of the closest level.
    /// </summary>
    [Range(0, 100)]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_SoulmateAffinity_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_SoulmateAffinity_Description))]
    public int SoulmateAffinity { get; set; } = 80;

    /// <summary>
    /// Gets or sets how long a companion leaves jewels, excellent and ancient items on the ground, so that the player can take them first.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_LootCourtesy_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_LootCourtesy_Description))]
    public TimeSpan LootCourtesy { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets or sets the comma-separated whispers which call a companion into the party.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_CallWords_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_CallWords_Description))]
    public string CallWords { get; set; } = "đến đây, lại đây, tới đây, qua đây, come, come here";

    /// <summary>
    /// Gets or sets the comma-separated messages in the party chat which make the companions follow without fighting.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_FollowWords_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_FollowWords_Description))]
    public string FollowWords { get; set; } = "theo, đi theo, rút, rút lui, follow, follow me, retreat";

    /// <summary>
    /// Gets or sets the comma-separated messages in the party chat which make the companions fight again.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_FightWords_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_FightWords_Description))]
    public string FightWords { get; set; } = "đánh, đánh đi, tấn công, fight, attack";

    /// <summary>
    /// Gets or sets the comma-separated messages in the party chat which make the companions stay where they are.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_HoldWords_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_HoldWords_Description))]
    public string HoldWords { get; set; } = "giữ chỗ, đứng đây, ở đây, hold, stay, wait here";

    /// <summary>
    /// Gets or sets the comma-separated messages in the party chat which allow the companions to pick up valuable items at once.
    /// </summary>
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_LootWords_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_LootWords_Description))]
    public string LootWords { get; set; } = "nhặt đồ, nhặt đi, loot, pick up";

    /// <summary>
    /// Gets or sets the lines a companion whispers when it comes. Placeholder: <c>{player}</c>.
    /// </summary>
    [MemberOfAggregate]
    [ScaffoldColumn(true)]
    [CollapsedByDefault]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_ComingLines_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_ComingLines_Description))]
    public ICollection<BotChatLine> ComingLines { get; set; } = new List<BotChatLine>();

    /// <summary>
    /// Gets or sets the lines a companion whispers when it has no time to come. Placeholder: <c>{player}</c>.
    /// </summary>
    [MemberOfAggregate]
    [ScaffoldColumn(true)]
    [CollapsedByDefault]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_BusyLines_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_BusyLines_Description))]
    public ICollection<BotChatLine> BusyLines { get; set; } = new List<BotChatLine>();

    /// <summary>
    /// Gets or sets the lines a bot answers when a player calls it or gives it an order, but doesn't know it well enough. Placeholder: <c>{player}</c>.
    /// </summary>
    [MemberOfAggregate]
    [ScaffoldColumn(true)]
    [CollapsedByDefault]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_StrangerLines_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_StrangerLines_Description))]
    public ICollection<BotChatLine> StrangerLines { get; set; } = new List<BotChatLine>();

    /// <summary>
    /// Gets or sets the lines one companion says in the party chat when an order was given. Placeholder: <c>{player}</c>.
    /// </summary>
    [MemberOfAggregate]
    [ScaffoldColumn(true)]
    [CollapsedByDefault]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_OrderLines_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_OrderLines_Description))]
    public ICollection<BotChatLine> OrderLines { get; set; } = new List<BotChatLine>();

    /// <summary>
    /// Gets or sets the lines a companion says in the party chat when it reached the next level of affinity. Placeholder: <c>{player}</c>.
    /// </summary>
    [MemberOfAggregate]
    [ScaffoldColumn(true)]
    [CollapsedByDefault]
    [Display(ResourceType = typeof(PlugInResources), Name = nameof(PlugInResources.BotCompanionConfiguration_CloserLines_Name), Description = nameof(PlugInResources.BotCompanionConfiguration_CloserLines_Description))]
    public ICollection<BotChatLine> CloserLines { get; set; } = new List<BotChatLine>();

    /// <summary>
    /// Creates the default configuration, with the default lines.
    /// </summary>
    /// <returns>The default configuration.</returns>
    public static BotCompanionConfiguration CreateDefault()
    {
        return new BotCompanionConfiguration
        {
            ComingLines = CreateLines(
                ("on my way, {player}", "tới liền, {player}!"),
                ("coming!", "đợi mình chút, đang tới"),
                ("sure, invite accepted", "ok, mình qua với bạn")),
            BusyLines = CreateLines(
                ("sorry, busy right now. ask me again in a bit", "mình đang bận tí, lát gọi lại nha"),
                ("can't right now, {player}", "giờ chưa đi được, {player} ơi")),
            StrangerLines = CreateLines(
                ("do i know you? let's hunt together first", "mình chưa thân lắm, đi săn chung thêm đã nhé"),
                ("maybe when we know each other better", "để quen thêm chút rồi tính, {player}")),
            OrderLines = CreateLines(
                ("ok", "ok"),
                ("got it, {player}", "rõ, {player}"),
                ("will do", "để mình")),
            CloserLines = CreateLines(
                ("good to have you around, {player}", "đi với {player} vui thật"),
                ("we make a good team", "tụi mình hợp cạ ghê")),
        };
    }

    /// <summary>
    /// Gets the level of the affinity.
    /// </summary>
    /// <param name="affinity">The affinity.</param>
    /// <returns>The level.</returns>
    internal BotCompanionLevel GetLevel(int affinity)
    {
        if (affinity >= this.SoulmateAffinity)
        {
            return BotCompanionLevel.Soulmate;
        }

        if (affinity >= this.ComradeAffinity)
        {
            return BotCompanionLevel.Comrade;
        }

        return affinity >= this.CompanionAffinity ? BotCompanionLevel.Companion : BotCompanionLevel.Acquaintance;
    }

    private static List<BotChatLine> CreateLines(params (string English, string Vietnamese)[] texts)
        => texts
            .Select(text => new BotChatLine { Text = new LocalizedString(text.English).WithTranslation(CultureInfo.GetCultureInfo("vi"), text.Vietnamese) })
            .ToList();
}
