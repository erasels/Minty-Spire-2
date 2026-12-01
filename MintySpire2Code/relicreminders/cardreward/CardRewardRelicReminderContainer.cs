using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MintySpire2.MintySpire2Code.config;
using MintySpire2.MintySpire2Code.util;

namespace MintySpire2.MintySpire2Code.relicreminders.cardreward;

[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.OptionSelected))]
internal static class CardRewardRelicReminderContainer
{
    private const string NodeName = "MintyCardRewardRelicReminders";
    private const float IconSize = 64f;

    // The picker awaits a new selection after a reroll or an additional pick
    [HarmonyPrefix]
    private static void Refresh(NCardRewardSelectionScreen __instance)
    {
        var banner = __instance._banner;
        var previous = banner.GetNodeOrNull<HBoxContainer>(NodeName);
        if (previous != null)
        {
            banner.RemoveChild(previous);
            previous.QueueFree();
        }

        if (!Config.OutOfCombatReminders || __instance._options.Count == 0 || Wiz.p() is not { } player)
            return;

        var relics = CardRewardRelicReminderService.GetReminders(player).ToList();
        if (relics.Count == 0)
            return;

        var row = new HBoxContainer
        {
            Name = NodeName,
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        banner.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        row.OffsetTop = -IconSize;
        row.OffsetBottom = 0;
        foreach (var relic in relics)
            row.AddChild(new TextureRect
            {
                Texture = relic.Icon,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(IconSize, IconSize),
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
    }
}
