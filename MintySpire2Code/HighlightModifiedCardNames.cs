using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MintySpire2.MintySpire2Code.config;

namespace MintySpire2.MintySpire2Code;

/**
 * Modified card title highlighting is based on the original mod by Plüschgiraffe.
 * Originally published via this mod: https://steamcommunity.com/sharedfiles/filedetails/?id=3762778574
 * Updated with logic for added replay or other keywords (like from Hidden Gem).
 */
[HarmonyPatch(typeof(NCard))]
internal static class HighlightModifiedCardNames
{
    private static string _previousColor = Config.HighlightEnchantsColor;
    private static string _previousOutlineColor = Config.HighlightEnchantsOutlineColor;
    private static Color _highlightColor = new(Config.HighlightEnchantsColor);
    private static Color _highlightOutlineColor = new(Config.HighlightEnchantsOutlineColor);
    private static readonly Dictionary<(CardModel, int), CardModel> UpgradedDefaults = new();
    private const string AccentName = "MintyUpgradeAccent";
    
    // Measure height separately for each glyph, from 0 at the top to 1 at the bottom.
    // Keep the accent fill and outline above the selected cutoff
    private static readonly ShaderMaterial AccentMaterial = new()
    {
        Shader = new Shader
        {
            Code = """
                shader_type canvas_item;
                uniform float coverage;
                varying float glyph_y;

                void vertex() {
                    // Bottom corners of each glyph quad, including the sixth GLES triangle vertex.
                    int corner = VERTEX_ID % 6;
                    glyph_y = (corner == 1 || corner == 2 || corner == 5) ? 1.0 : 0.0;
                }

                void fragment() {
                    float edge = max(fwidth(glyph_y), 0.001) * 0.5;
                    COLOR.a *= 1.0 - smoothstep(coverage - edge, coverage + edge, glyph_y);
                }
                """
        }
    };

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCard.UpdateTitleLabel))]
    private static void Postfix(NCard __instance, MegaLabel ____titleLabel)
    {
        var card = __instance.Model;
        if (!Config.HighlightEnchants || card is null || !ShouldHighlight(card))
        {
            ____titleLabel.GetNodeOrNull<Label>(AccentName)?.Hide();
            return;
        }

        if (_previousColor != Config.HighlightEnchantsColor || _previousOutlineColor != Config.HighlightEnchantsOutlineColor)
        {
            _previousColor = Config.HighlightEnchantsColor;
            _highlightColor = new Color(Config.HighlightEnchantsColor);
            _previousOutlineColor = Config.HighlightEnchantsOutlineColor;
            _highlightOutlineColor = new Color(Config.HighlightEnchantsOutlineColor);
        }

        UpdateAccent(____titleLabel, card.IsUpgraded);
        ____titleLabel.AddThemeColorOverride( ThemeConstants.Label.FontColor, _highlightColor);

        // change title outline color of modified cards
        ____titleLabel.AddThemeColorOverride(ThemeConstants.Label.FontOutlineColor, _highlightOutlineColor);
    }

    // Keep an upgrade label to blend in via shader
    private static void UpdateAccent(MegaLabel title, bool enabled)
    {
        var accent = title.GetNodeOrNull<Label>(AccentName);
        if (!enabled || Config.UpgradeAccentCoverage <= 0)
        {
            accent?.Hide();
            return;
        }

        AccentMaterial.SetShaderParameter("coverage", Config.UpgradeAccentCoverage / 100f);
        if (accent == null)
        {
            accent = new Label
            {
                Name = AccentName,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Material = AccentMaterial,
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled
            };
            title.AddChild(accent);
            accent.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

            accent.AddThemeColorOverride("font_shadow_color", Colors.Transparent);
        }

        accent.AddThemeConstantOverride("outline_size", title.GetThemeConstant("outline_size"));
        accent.AddThemeColorOverride("font_outline_color", new Color(StsColors.green.Darkened(0.55f), _highlightOutlineColor.A));
        accent.Text = title.Text;
        accent.TextDirection = title.TextDirection;
        accent.Language = title.Language;
        accent.HorizontalAlignment = title.HorizontalAlignment;
        accent.VerticalAlignment = title.VerticalAlignment;
        accent.AutowrapMode = title.AutowrapMode;
        accent.AddThemeFontOverride("font", title.GetThemeFont("font"));
        accent.AddThemeFontSizeOverride("font_size", title.GetThemeFontSize("font_size"));
        accent.AddThemeColorOverride("font_color", new Color(StsColors.green, _highlightColor.A));
        accent.Show();
    }

    private static bool ShouldHighlight(CardModel card)
    {
        if (card.Enchantment != null) return true;
        if (!card.IsMutable) return false;

        var keywords = card.GetKeywordsWithSources(KeywordSources.Local);
        if (keywords.Count == 0 && card.BaseReplayCount == 0) 
            return false;

        // Compare with a normal card at the same upgrade level. Compat for modded wackyness
        var baseline = card.CanonicalInstance;
        if (card.IsUpgraded)
        {
            var key = (baseline, card.CurrentUpgradeLevel);
            if (!UpgradedDefaults.TryGetValue(key, out var upgraded))
            {
                // Upgrade a separate reference copy and reuse it for later title refreshes
                upgraded = baseline.ToMutable();
                for (var i = 0; i < card.CurrentUpgradeLevel; i++)
                {
                    upgraded.UpgradeInternal();
                    upgraded.FinalizeUpgradeInternal();
                }

                UpgradedDefaults.Add(key, upgraded);
            }

            baseline = upgraded;
        }

        // Extra base Replay or a local keyword not from the reference copy means it was given from some other effect.
        // A missing keyword alone leaves the title unchanged
        return card.BaseReplayCount > baseline.BaseReplayCount || !keywords.IsSubsetOf(baseline.GetKeywordsWithSources(KeywordSources.Local));
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCard.SubscribeToModel))]
    private static void Subscribe(NCard __instance, CardModel? model)
    {
        if (model == null || !__instance.IsInsideTree()) 
            return;
        model.KeywordsChanged += __instance.UpdateTitleLabel;
        model.ReplayCountChanged += __instance.UpdateTitleLabel;
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(NCard.UnsubscribeFromModel))]
    private static void Unsubscribe(NCard __instance, CardModel? model)
    {
        if (model == null) return;
        model.KeywordsChanged -= __instance.UpdateTitleLabel;
        model.ReplayCountChanged -= __instance.UpdateTitleLabel;
    }
}
