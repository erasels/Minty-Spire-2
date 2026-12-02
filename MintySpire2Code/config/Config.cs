using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;

namespace MintySpire2.MintySpire2Code.config;

public class Config : SimpleModConfig
{
    
    [ConfigHideInUI]
    [ConfigSlider(0.1, 1.0, 0.1, Format = "{0:0.0}x")]
    public static double ShuffleSpeed { get; set; } = 0.5;
    
    [ConfigSection("combat")]
    public static bool ShowIncomingDamage { get; set; } = true;
    [ConfigVisibleIf(nameof(ShowIncomingDamage), true)]
    public static bool ShowIncomingDamageTooltip { get; set; } = true;
    [ConfigVisibleIf(nameof(ShowIncomingDamage), true)]
    [ConfigSlider(8, 30)]
    public static int IncomingDamageSize { get; set; } = 14;
    
    [ConfigSection("reminders")]
    public static bool CardOverlayReminders { get; set; } = true;
    [ConfigVisibleIf(nameof(CardOverlayReminders), true)]
    public static bool RelicCardGlow { get; set; } = true;
    public static bool EndTurnButtonReminders { get; set; } = true;
    public static bool OutOfCombatReminders { get; set; } = true;
    
    [ConfigSection("misc")]
    public static bool HideCommonKeywordTooltips { get; set; } = false;
    public static bool ChangeRewardOrder { get; set; } = true;
    public static bool ShowCardRemovalCost { get; set; } = true;
    public static bool StickyMapLegendHighlights { get; set; } = true;
    public static bool EnableJokes { get; set; } = true;
    
    // Should be renamed to Modified Cards but that would reset the config so keeping it as is
    public static bool HighlightEnchants { get; set; } = true;
    [ConfigVisibleIf(nameof(HighlightEnchants))]
    [ConfigColorPicker(EditAlpha = false)]
    public static string HighlightEnchantsColor { get; set; } = "#EE82EE"; // purple
    [ConfigVisibleIf(nameof(HighlightEnchants))]
    [ConfigColorPicker(EditAlpha = false)]
    public static string HighlightEnchantsOutlineColor { get; set; } = "#6F1F6F"; // dark pink
    [ConfigVisibleIf(nameof(HighlightEnchants))]
    [ConfigSlider(0, 90, 5, Format = "{0:0}%")]
    public static int UpgradeAccentCoverage { get; set; } = 40;
    
    public override void SetupConfigUI(Control optionContainer)
    {
        MintyInit.Logger.Debug("Setting up SimpleModConfig " + GetType().FullName);
        // Put both pickers on one row since they change the same card title
        // Doing this before adding them to the tree so BaseLib keeps the color change signals connected
        var options = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        options.AddThemeConstantOverride("separation", optionContainer.GetThemeConstant("separation"));
        GenerateOptionsForAllProperties(options);
        
        var textRow = options.GetNode<NConfigOptionRow>("%" + nameof(HighlightEnchantsColor));
        var outlineRow = options.GetNode<NConfigOptionRow>("%" + nameof(HighlightEnchantsOutlineColor));
        var section = textRow.GetParent();
        var divider = section.GetChild<Control>(textRow.GetIndex() + 1);
        var colors = new HBoxContainer();
        
        section.AddChild(colors);
        section.MoveChild(colors, textRow.GetIndex());
        textRow.Reparent(colors, false);
        divider.Reparent(colors, false);
        divider.CustomMinimumSize = new Vector2(2, 0);
        outlineRow.Reparent(colors, false);
        foreach (var row in new[] { textRow, outlineRow })
        {
            row.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.SettingControl.CustomMinimumSize = new Vector2(64, 64);
        }
        
        // Modified (+ Upgraded) Card preview
        var preview = new ModifiedCardPreview { Visible = HighlightEnchants };
        colors.Visible = preview.Visible;
        preview.VisibilityChanged += () => colors.Visible = preview.Visible;
        section.AddChild(preview);
        
        optionContainer.AddChild(options);
        AddRestoreDefaultsButton(optionContainer);
        SetupFocusNeighbors(optionContainer);
        var textButton = textRow.SettingControl.GetChild<ColorPickerButton>(0);
        var outlineButton = outlineRow.SettingControl.GetChild<ColorPickerButton>(0);
        textButton.FocusNeighborRight = textButton.GetPathTo(outlineButton);
        outlineButton.FocusNeighborLeft = outlineButton.GetPathTo(textButton);
    }
}
