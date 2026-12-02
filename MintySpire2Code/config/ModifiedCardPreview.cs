using Godot;
using MintySpire2.MintySpire2Code.util;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace MintySpire2.MintySpire2Code.config;

/// <summary>
/// Modified card preview for the Config, made by EricB.
/// This was modified to show a second upgraded version next to it because of the added accent.
/// </summary>
internal partial class ModifiedCardPreview : Control
{
    private const float PreviewScale = 0.80f;
    private const float PreviewVerticalPadding = 20f;

    private const float CardGap = 16f;
    private readonly List<NCard> _cards = [];
    private (string Text, string Outline, bool Enabled, int Coverage)? _previousSettings;

    public ModifiedCardPreview()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
    }

    public override void _Ready()
    {
        // Show the same enchanted card twice so you can see how the colors look with and without the green upgrade accent
        AddPreviewCard(upgraded: false);
        AddPreviewCard(upgraded: true);
        Resized += PositionCards;
        PositionCards();
    }

    private void AddPreviewCard(bool upgraded)
    {
        var card = ModelDb.Card<StrikeIronclad>().ToMutable();
        CardCmd.Enchant<Sharp>(card, 1m);
        if (upgraded)
        {
            CompatHelper.UpgradeAndFinalize(card);
        }

        var node = NCard.Create(card);
        if (node == null)
            return;

        node.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(node);
        _cards.Add(node);
    }

    private void PositionCards()
    {
        if (_cards.Count == 0 || Size.X <= CardGap)
            return;

        var gapWidth = CardGap * (_cards.Count - 1);
        var scale = Mathf.Min(PreviewScale, (Size.X - gapWidth) / (_cards.Count * NCard.defaultSize.X));
        var cardSize = NCard.defaultSize * scale;
        CustomMinimumSize = new Vector2(0, cardSize.Y + PreviewVerticalPadding);
        var centerX = (Size.X - (_cards.Count - 1) * (cardSize.X + CardGap)) / 2;
        foreach (var node in _cards)
        {
            node.Scale = Vector2.One * scale;
            node.Position = new Vector2(centerX, PreviewVerticalPadding + cardSize.Y / 2);
            centerX += cardSize.X + CardGap;
        }
    }

    public override void _Process(double delta)
    {
        var settings = (Config.HighlightEnchantsColor, Config.HighlightEnchantsOutlineColor, Config.HighlightEnchants, Config.UpgradeAccentCoverage);
        if (_previousSettings == settings)
            return;

        _previousSettings = settings;
        Visible = Config.HighlightEnchants;
        if (Visible)
            foreach (var card in _cards)
                card.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
    }
}
