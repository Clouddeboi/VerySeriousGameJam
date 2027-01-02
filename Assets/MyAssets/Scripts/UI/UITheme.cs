using TMPro;
using UnityEngine;

// Look of one code-built menu button. Empty sprite/font fall back to the theme's ButtonSprite / Font.
[System.Serializable]
public class MenuButtonStyle
{
    public string Label;
    public Vector2 Size = new Vector2(500f, 110f);
    public Color Color = Color.white;
    [Tooltip("Empty = the theme's ButtonSprite")]
    public Sprite Sprite;
    [Tooltip("Empty = the global Font")]
    public TMP_FontAsset Font;
    public float FontSize = 48f;
    public Color TextColor = Color.white;
}

// Starting look for the UI builder (Tools > UI). Most menus, panels and popups are real scene objects and
// prefabs now; the builder reads these values only when it creates or rebuilds them, so changing a value
// here does NOT affect already-built UI (edit the prefab or scene object instead).
// Still read at runtime: sounds, rarity/element colours, HP text, target border, turn flash, journal key,
// tooltip/journal card text styling and the Items menu look.
// Leave any sprite empty to fall back to a flat colour.
[CreateAssetMenu(fileName = "UITheme", menuName = "SlotGame/UI/UI Theme")]
public class UITheme : ScriptableObject
{
    [Header("Font (used by all code-built UI and HP text; empty = TMP default)")]
    public TMP_FontAsset Font;

    [Header("Screens")]
    public Sprite ScreenBackground;
    public Color ScreenBackgroundColor = new Color(0.08f, 0.07f, 0.12f, 1f);

    [Header("Panels (info panel, recruitment window)")]
    public Sprite PanelSprite;
    public Color PanelColor = new Color(0.14f, 0.14f, 0.2f, 1f);
    public Color DimmerColor = new Color(0f, 0f, 0f, 0.75f);

    [Header("Portrait frame")]
    public Sprite PortraitFrameSprite;
    public Color PortraitFrameColor = Color.white;

    [Header("Buttons (sprite is used for all; colours tint it)")]
    public Sprite ButtonSprite;
    public Color ConfirmButtonColor = new Color(0.2f, 0.6f, 0.3f, 1f);
    public Color CancelButtonColor = new Color(0.5f, 0.25f, 0.25f, 1f);
    public Color ButtonTextColor = Color.white;

    [Header("Character cards")]
    public Sprite CardSprite;
    public Color CardColor = new Color(0.25f, 0.3f, 0.45f, 1f);
    public Color CardSelectedColor = new Color(0.85f, 0.65f, 0.15f, 1f);
    public Color CardLockedColor = new Color(0.15f, 0.15f, 0.17f, 1f);
    public Color CardLockedTextColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("General text")]
    public Color TextColor = Color.white;
    public Color WarningTextColor = new Color(1f, 0.5f, 0.4f, 1f);

    [Header("Item rarity colours (card borders)")]
    public Color CommonColor = new Color(0.65f, 0.65f, 0.65f, 1f);
    public Color RareColor = new Color(0.25f, 0.5f, 0.95f, 1f);
    public Color EpicColor = new Color(0.65f, 0.3f, 0.85f, 1f);
    public Color LegendaryColor = new Color(1f, 0.8f, 0.15f, 1f);
    [UnityEngine.Serialization.FormerlySerializedAs("MythicalColor")]
    public Color MythicColor = new Color(0.9f, 0.2f, 0.2f, 1f);

    [Tooltip("Frame sprite with a transparent centre, tinted by rarity. Empty = a plain coloured outline.")]
    public Sprite ItemBorderSprite;
    public float ItemBorderThickness = 8f;
    [Range(20f, 100f)] public float ItemEffectTextPercent = 55f;

    [Header("Skip turn button (next to the spin button)")]
    public string SkipTurnLabel = "Skip ({0})";
    public Vector2 SkipTurnButtonSize = new Vector2(200f, 60f);
    [Tooltip("Offset from the spin button's position")]
    public Vector2 SkipTurnButtonOffset = new Vector2(0f, -100f);

    [Header("Gold counter")]
    public Color GoldGainColor = new Color(0.3f, 1f, 0.3f, 1f);
    [Tooltip("Seconds the +x shows before it counts into the total")]
    public float GoldGainHold = 0.5f;
    public float GoldCountTime = 0.8f;
    [Tooltip("Shake distance in pixels while counting")]
    public float GoldShake = 4f;
    [Tooltip("Offset of the +x from the right edge of the gold text")]
    public Vector2 GoldGainOffset = new Vector2(12f, 0f);

    [Header("Reward reveal and coin rain")]
    [Tooltip("Seconds each item takes to reveal: Common, Rare, Epic, Legendary, Mythic")]
    public float[] RevealTimes = { 0.5f, 0.9f, 1.4f, 2f, 2.8f };
    public float RevealGap = 0.15f;
    [Tooltip("Max shake in pixels, reached at the end of the build-up")]
    public float RevealShake = 6f;
    [Tooltip("Seconds the black cover and text take to fade away")]
    public float RevealFade = 0.08f;
    public float RevealPopScale = 1.2f;
    public float RevealPopTime = 0.2f;
    [Tooltip("How much the border flares white while it expands")]
    [Range(0f, 1f)] public float RevealGlow = 0.8f;
    [Tooltip("Chips and coins that rain down on both sides. Empty = the coin flip sprites.")]
    public Sprite[] RainSprites;
    [Tooltip("Font size of item names on reward choices (0 = the button's own size)")]
    public float RewardItemNameSize = 0f;
    [Tooltip("Font size of item names in shops and the Black Market (0 = the button's own size)")]
    public float ShopItemNameSize = 0f;
    public float RainRate = 40f;
    public float RainLifetime = 2.2f;
    [Tooltip("Particle size as a fraction of the screen height")]
    public float RainSize = 0.06f;
    [Tooltip("Width of each rain strip as a fraction of the screen width")]
    [Range(0.05f, 0.5f)] public float RainWidth = 0.15f;

    // Item name in its rarity colour, optionally at a fixed font size
    public string ItemTitle(string name, Rarity rarity, float size)
    {
        string hex = ColorUtility.ToHtmlStringRGB(GetRarityColor(rarity));
        string sized = size > 0f ? $"<size={size:0}>{name}</size>" : name;
        return $"<color=#{hex}>{sized}</color>";
    }

    public float GetRevealTime(Rarity rarity)
    {
        int i = Mathf.Clamp((int)rarity, 0, RevealTimes.Length - 1);
        return RevealTimes.Length == 0 ? 0.5f : RevealTimes[i];
    }

    public Color GetRarityColor(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Rare: return RareColor;
            case Rarity.Epic: return EpicColor;
            case Rarity.Legendary: return LegendaryColor;
            case Rarity.Mythic: return MythicColor;
            default: return CommonColor;
        }
    }

    [Header("Option rooms (Sacrifice altar, Blessing altar)")]
    public float RoomTitleSize = 50f;
    public Vector2 RoomTitleSizeDelta = new Vector2(1300f, 140f);
    public float RoomTitleTopOffset = 20f;
    [Range(0.2f, 1f)] public float RoomSubtitleScale = 0.6f;
    public Vector2 RoomListSize = new Vector2(1000f, 600f);
    public Vector2 RoomListOffset = new Vector2(0f, -40f);
    public float RoomOptionSpacing = 20f;
    public Vector2 RoomOptionButtonSize = new Vector2(1000f, 110f);
    public float RoomOptionFontSize = 36f;
    public Color RoomOptionColor = new Color(0.2f, 0.6f, 0.3f, 1f);
    public Vector2 RoomLeaveButtonSize = new Vector2(1000f, 90f);
    public float RoomLeaveFontSize = 36f;
    public Color RoomLeaveColor = new Color(0.5f, 0.25f, 0.25f, 1f);
    public string RoomLeaveLabel = "Leave";
    public string SacrificeTitle = "Sacrifice Altar";
    public string SacrificeSubtitle = "Give up one strength to gain another";
    public string BlessingTitle = "Blessing Altar";
    public string BlessingSubtitle = "Choose a blessing. Your living party is fully healed.";
    public string ReviveOptionLabel = "Revive a fallen member\n<size=60%>Returns at full HP with 1 round of immunity</size>";
    public string RevivePickerLabel = "Revive";

    [Header("Ambush coin flip")]
    public string AmbushTitle = "Ambush?";
    public string AmbushSubtitle = "Call the coin. Guess wrong and you are ambushed.";
    public string HeadsLabel = "Heads";
    public string TailsLabel = "Tails";
    public string AmbushWinTitle = "Lucky call!";
    public string AmbushWinSubtitle = "The ambush never comes.";
    public string AmbushLoseTitle = "Ambushed!";
    public string AmbushLoseSubtitle = "An elite and three of its allies attack.";
    public string AmbushContinueLabel = "Continue";
    public string AmbushFlippingTitle = "Flipping...";
    public Sprite CoinHeadsSprite;
    public Sprite CoinTailsSprite;
    public Vector2 CoinSize = new Vector2(250f, 250f);
    [Tooltip("Seconds the coin spins before landing")]
    public float CoinSpinDuration = 1.2f;
    [Tooltip("Seconds between coin face swaps (like the reel spin)")]
    public float CoinFrameInterval = 0.07f;
    public float CoinResultPause = 0.4f;
    public float CoinPopScale = 1.4f;
    public float CoinPopDuration = 0.15f;
    [Tooltip("Distance of the Heads/Tails buttons from the bottom of the screen")]
    public float AmbushButtonsBottomOffset = 120f;
    public float AmbushButtonSpacing = 40f;
    public Vector2 AmbushButtonSize = new Vector2(380f, 110f);
    public float AmbushButtonFontSize = 40f;
    public Color AmbushButtonColor = new Color(0.2f, 0.6f, 0.3f, 1f);
    public Vector2 CoinOffset = Vector2.zero;

    [Header("Attack icon row (above the slot machine)")]
    public Vector2 AttackIconSize = new Vector2(64f, 64f);
    public float AttackIconSpacing = 8f;
    public int AttackPlusFontSize = 48;
    public Color AttackPlusColor = Color.white;
    public string AttackPlusText = "+";
    [Tooltip("Seconds a copy of the icon takes to float from the reel into the row")]
    public float AttackIconFlyTime = 0.35f;
    [Tooltip("Seconds between one reel landing and the next extra roll")]
    public float AttackIconStagger = 0.15f;
    public string JackpotText = "Jackpot!";
    [Tooltip("Used when jackpots hit in a row; {0} = the streak count")]
    public string JackpotStreakText = "Jackpot x{0}!";
    public Color JackpotColor = new Color(1f, 0.84f, 0f, 1f);
    public int JackpotFontSize = 56;
    [Tooltip("Pixels between the top of the icons and the text")]
    public float JackpotOffset = 30f;
    public float JackpotPopTime = 0.3f;
    public float JackpotPopScale = 1.6f;
    public float JackpotShakeTime = 0.4f;
    [Tooltip("Side-to-side shake in pixels; multiplied by the jackpot count")]
    public float JackpotShakeMagnitude = 8f;
    [Tooltip("Extra pop scale added per additional jackpot")]
    public float JackpotPopScalePerExtra = 0.25f;
    [Tooltip("Pitch of the jackpot sound at 1 jackpot, and the increase per additional one")]
    public float JackpotPitchBase = 1f;
    public float JackpotPitchStep = 0.15f;
    [Tooltip("Pitch stops rising after this many jackpots")]
    public int JackpotPitchMaxCount = 3;

    [Header("Hit particles")]
    [Tooltip("Spawned at a random point on the hit enemy's sprite, one per hit")]
    public GameObject HitParticlePrefab;
    public float HitParticleBaseScale = 1f;
    [Tooltip("Extra scale at the strongest hit")]
    public float HitParticleMaxExtra = 1f;
    [Tooltip("Damage at which the particle reaches its maximum size")]
    public float HitParticleMaxDamage = 100f;
    public float HitParticleLifetime = 1f;
    [Tooltip("Spin speed in degrees per second (direction is random)")]
    public float HitMarkerSpin = 360f;
    public float HitMarkerPopTime = 0.15f;
    [Tooltip("Scale multiplier reached at the peak of the pop")]
    public float HitMarkerPopOvershoot = 1.4f;
    [Tooltip("Seconds fully visible before fading")]
    public float HitMarkerHold = 0.1f;
    public float HitMarkerFadeTime = 0.15f;

    [Header("Parry (enemy attacks, real time)")]
    [Tooltip("Seconds the target circle shows before the shrinking circle appears")]
    public float ParryTelegraph = 0.4f;
    [Tooltip("Fixed diameter the big circle starts at (canvas units). The target always spawns inside it.")]
    public float ParryOuterSize = 360f;
    [Tooltip("How fast the big circle shrinks (canvas units per second). A smaller target takes longer to reach.")]
    public float ParryShrinkSpeed = 350f;
    [Tooltip("Min and max diameter of the random target circle (canvas units); kept inside the big circle")]
    public Vector2 ParryTargetSize = new Vector2(100f, 220f);
    [Tooltip("Seconds either side of a perfect match that count as Perfect")]
    public float ParryPerfectWindow = 0.07f;
    [Tooltip("Seconds either side of a perfect match that count as Good")]
    public float ParryGoodWindow = 0.18f;
    [Range(0f, 1f)] public float ParryGoodReduction = 0.25f;
    [Tooltip("Extra damage taken when a Perfect-Only attack isn't perfectly parried")]
    public float ParryPerfectOnlyFailBonus = 0.2f;
    public float ParryPerfectHitStop = 0.15f;
    [Tooltip("Hollow circle sprite. Empty = a circle is generated.")]
    public Sprite ParryRingSprite;
    public Color ParryTargetColor = new Color(1f, 1f, 1f, 0.45f);
    public Color ParryShrinkColor = new Color(1f, 1f, 1f, 0.9f);
    public Color ParryPerfectColor = new Color(1f, 0.84f, 0f, 1f);
    public Color ParryGoodColor = new Color(0.4f, 1f, 0.5f, 1f);
    public Color ParryFailColor = new Color(1f, 0.3f, 0.3f, 1f);
    public string ParryPerfectText = "Perfect Parry!";
    public string ParryGoodText = "Good Parry!";
    public string ParryFailText = "Parry Failed!";

    [Header("Hit stop (seconds, real time)")]
    public float HitStopNormal = 0.05f;
    [Tooltip("Critical, Double Damage and OH-KO hits")]
    public float HitStopHeavy = 0.12f;

    [Header("Health bar trail")]
    public Color HealthBarTrailColor = new Color(1f, 0.85f, 0.4f, 1f);
    [Tooltip("Seconds the trail waits after a hit before draining")]
    public float HealthBarTrailDelay = 0.4f;
    [Tooltip("Drain speed in fraction of the full bar per second")]
    public float HealthBarTrailSpeed = 0.8f;

    [Header("Item activation feedback")]
    [Tooltip("Screen anchor (0-1) of the combat item row, under the slot machine")]
    public Vector2 ItemPopCombatAnchor = new Vector2(0.5f, 0.2f);
    [Tooltip("Screen anchor (0-1) of the room/reward item row, above the rewards panel")]
    public Vector2 ItemPopRoomAnchor = new Vector2(0.5f, 0.85f);
    [Tooltip("Screen anchor (0-1) of major item slams, over the slot machine")]
    public Vector2 ItemPopMajorAnchor = new Vector2(0.5f, 0.5f);
    public float ItemPopSize = 110f;
    public float ItemPopTime = 0.25f;
    [Tooltip("Short pause before each item appears")]
    public float ItemPopDelay = 0.1f;
    public float ItemPopStagger = 0.3f;
    public float ItemPopHold = 1f;
    public float ItemPopFade = 0.6f;
    public float ItemSlamSize = 260f;
    public float ItemSlamStartScale = 3f;
    public float ItemSlamTime = 0.15f;
    public float ItemSlamStagger = 0.7f;
    public float ItemSlamHold = 1.2f;
    public float ItemSlamShakeTime = 0.3f;
    public float ItemSlamShakeMagnitude = 0.3f;
    [Header("Reward character picker (room rewards and shop)")]
    [Tooltip("Optional full-screen background. Empty = flat colour.")]
    public Sprite PickerBackgroundSprite;
    public Color PickerBackgroundColor = new Color(0f, 0f, 0f, 0.8f);
    public float PickerTitleSize = 50f;
    public Vector2 PickerCardSize = new Vector2(300f, 420f);
    public float PickerCardSpacing = 20f;
    [Tooltip("Frame drawn behind the portrait. Empty = CardSprite.")]
    public Sprite PickerCardFrameSprite;
    public Color PickerCardColor = Color.white;
    public Color PickerFallenColor = new Color(0.3f, 0.3f, 0.3f, 1f);
    [Tooltip("Keep the portrait's aspect ratio instead of stretching it over the whole card.")]
    public bool PickerPortraitPreserveAspect;
    public Color PickerLabelStripColor = new Color(0f, 0f, 0f, 0.6f);
    public float PickerLabelStripHeight = 100f;
    public float PickerNameSize = 34f;
    public Color PickerNameColor = Color.white;

    [Header("Journal (opened with the key below)")]
    public KeyCode JournalKey = KeyCode.J;
    public Vector2 JournalPanelSize = new Vector2(1600f, 900f);
    public float JournalTabHeight = 70f;
    public Color JournalTabColor = new Color(0.2f, 0.3f, 0.45f, 1f);
    public Color JournalTabActiveColor = new Color(0.85f, 0.65f, 0.15f, 1f);
    public Vector2 JournalCardSize = new Vector2(320f, 270f);
    public Vector2 JournalCharacterCardSize = new Vector2(210f, 330f);
    public string JournalUnknownText = "???";

    [Header("Main menu title (built in code)")]
    public string MainMenuTitle = "DUNJO";
    [Tooltip("Empty = the global Font")]
    public TMP_FontAsset MainMenuTitleFont;
    public float MainMenuTitleSize = 200f;
    public Color MainMenuTitleColor = Color.white;
    public float MainMenuTitleTopOffset = 60f;

    [Header("Main menu buttons (top to bottom)")]
    public MenuButtonStyle StartButton = new MenuButtonStyle { Label = "Start Adventure", Color = new Color(0.2f, 0.6f, 0.3f, 1f) };
    public MenuButtonStyle ItemsButton = new MenuButtonStyle { Label = "Items", Color = new Color(0.2f, 0.3f, 0.45f, 1f) };
    public MenuButtonStyle QuitButton = new MenuButtonStyle { Label = "Close Game", Color = new Color(0.5f, 0.25f, 0.25f, 1f) };
    public float MainMenuButtonSpacing = 25f;
    [Tooltip("Distance of the button column's top from the screen centre (negative = below)")]
    public float MainMenuButtonsTopOffset = 0f;

    [Header("Items menu (main menu, toggles which items can appear in a run)")]    public Vector2 ItemsCellSize = new Vector2(110f, 110f);
    public float ItemsBorderThickness = 6f;
    public float ItemsCheckboxSize = 30f;
    public Color ItemsCellBackground = new Color(0.1f, 0.1f, 0.12f, 1f);
    public Color ItemsOffTint = new Color(0.3f, 0.3f, 0.3f, 1f);
    public Color ItemsCheckboxColor = Color.white;

    [Header("Party panel (top-left button and character cards)")]
    public KeyCode PartyPanelKey = KeyCode.Tab;
    public string PartyButtonLabel = "Party";
    [Tooltip("Empty = ButtonSprite.")]
    public Sprite PartyButtonSprite;
    public Color PartyButtonColor = new Color(0.2f, 0.3f, 0.45f, 1f);
    public Vector2 PartyButtonSize = new Vector2(160f, 70f);
    public float PartyButtonFontSize = 32f;
    [Tooltip("Offset from the top-left corner of the screen, used only if no gold counter is found.")]
    public Vector2 PartyButtonOffset = new Vector2(20f, -20f);
    public Sprite PartyPanelSprite;
    public Color PartyPanelColor = new Color(0.05f, 0.05f, 0.08f, 0.92f);
    [Tooltip("Dims the rest of the screen while the panel is open; clicking it closes the panel.")]
    public Color PartyOutsideColor = new Color(0f, 0f, 0f, 0.25f);
    public float PartyPanelWidth = 900f;
    public float PartyPanelMargin = 20f;
    public float PartyCardSpacing = 12f;
    public float PartyCardPadding = 10f;
    [Tooltip("Empty = CardSprite.")]
    public Sprite PartyCardSprite;
    public Color PartyCardColor = new Color(0.16f, 0.16f, 0.2f, 1f);
    public Color PartyDeadCardColor = new Color(0.25f, 0.1f, 0.1f, 1f);
    public float PartyPortraitWidth = 200f;
    public float PartyPortraitStripHeight = 80f;
    [Tooltip("Gap between the gold counter and the Party button.")]
    public float PartyButtonGap = 10f;
    public float PartyNameSize = 30f;
    public float PartyStatSize = 22f;
    public float PartyReelSize = 18f;
    public float PartyItemIconSize = 44f;
    [Tooltip("Empty = the theme font.")]
    public TMP_FontAsset PartyFont;
    [Tooltip("Reel odds text shrinks down to this size if a list doesn't fit.")]
    public float PartyReelMinSize = 10f;
    public Color PartyDeadTextColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    public Color PartyGainColor = new Color(0.35f, 0.85f, 0.4f, 1f);
    public Color PartyLossColor = new Color(0.9f, 0.3f, 0.3f, 1f);

    [Header("Tooltips (shared by every tooltip in the game)")]
    [Tooltip("Seconds the pointer must rest on an element before its tooltip shows.")]
    public float TooltipDelay = 0.15f;
    [Tooltip("Empty = theme font.")]
    public TMP_FontAsset TooltipFont;
    public Sprite TooltipBackgroundSprite;
    public Color TooltipBackgroundColor = new Color(0.05f, 0.05f, 0.08f, 0.95f);
    public float TooltipWidth = 420f;
    public float TooltipPadding = 14f;
    [Tooltip("Distance from the cursor to the tooltip's corner.")]
    public Vector2 TooltipOffset = new Vector2(24f, 24f);
    public float TooltipIconSize = 48f;
    public float TooltipTitleSize = 30f;
    public float TooltipBodySize = 22f;
    public Color TooltipTitleColor = Color.white;
    public Color TooltipValuesColor = new Color(0.6f, 0.9f, 0.6f, 1f);
    public Color TooltipDurationColor = new Color(0.9f, 0.8f, 0.4f, 1f);
    public Color TooltipConditionColor = new Color(0.7f, 0.8f, 1f, 1f);
    public string TooltipConditionLabel = "Condition:";

    [Header("Shop reroll button")]
    [Tooltip("{0} is replaced with the current cost.")]
    public string RerollButtonLabel = "Reroll ({0}g)";
    public Sprite RerollButtonSprite;
    public Color RerollButtonColor = new Color(0.25f, 0.4f, 0.6f, 1f);
    public Vector2 RerollButtonSize = new Vector2(360f, 80f);
    public float RerollButtonFontSize = 36f;
    [Tooltip("Offset from the bottom centre of the shop panel.")]
    public Vector2 RerollButtonOffset = new Vector2(0f, 140f);

    [Header("Skip rewards button (room reward screen)")]
    public string SkipButtonLabel = "Skip Rewards";
    [Tooltip("Empty = ButtonSprite.")]
    public Sprite SkipButtonSprite;
    public Color SkipButtonColor = new Color(0.5f, 0.25f, 0.25f, 1f);
    public Vector2 SkipButtonSize = new Vector2(360f, 80f);
    public float SkipButtonFontSize = 36f;
    [Tooltip("Offset from the bottom centre of the reward screen.")]
    public Vector2 SkipButtonOffset = new Vector2(0f, 60f);

    [Header("Health bars (optional sprite overrides — leave empty to keep the prefab's art)")]
    public Sprite HealthBarBackgroundSprite;
    public Sprite HealthBarFillSprite;
    public bool OverrideFillColor;
    public Color HealthBarFillColor = new Color(0.8f, 0.15f, 0.15f, 1f);
    public Color HPTextColor = Color.white;
    public Color HPTextOutlineColor = Color.black;
    [Range(0f, 1f)] public float HPTextOutlineWidth = 0.3f;

    [Header("Enemy tier icons (shown right of the enemy health bar, empty = none)")]
    public Sprite EliteIcon;
    public Sprite MiniBossIcon;
    public Sprite BossIcon;

    [Header("Selected enemy border")]
    [Tooltip("Optional frame sprite (ideally 9-sliced) stretched around the enemy. Empty = coloured line.")]
    public Sprite TargetBorderSprite;
    public Color TargetBorderColor = new Color(1f, 0.85f, 0.1f, 1f);
    public float TargetBorderWidth = 0.06f;
    public float TargetBorderPadding = 0.1f;

    [Header("Active character flash")]
    public Color TurnFlashColor = Color.white;
    [Range(0f, 1f)] public float TurnFlashMaxAlpha = 0.75f;
    public float TurnFlashSpeed = 3f;

    [Header("Button hover (applies to every code-built button)")]
    public Color ButtonHoverTint = new Color(1f, 0.92f, 0.6f, 1f);
    public Color ButtonPressedTint = new Color(0.7f, 0.7f, 0.7f, 1f);
    public float ButtonHoverScale = 1.08f;
    public float ButtonHoverScaleSpeed = 14f;

    [Header("UI sound effects (all optional)")]
    [Range(0f, 1f)] public float SfxVolume = 1f;
    public AudioClip HoverSfx;
    public AudioClip ClickSfx;
    public AudioClip BackSfx;           // Main Menu / Back / Leave
    public AudioClip SelectSfx;         // choosing a character card or a party member
    public AudioClip LockedSfx;         // clicking a locked character
    public AudioClip StartRunSfx;       // starting the adventure
    public AudioClip PartyJoinSfx;      // a recruit joins the party
    public AudioClip ReplaceSfx;        // a party member is replaced
    public AudioClip ErrorSfx;          // recruitment failed

    [System.Serializable]
    public class ButtonSfx
    {
        [Tooltip("The button's label, e.g. Recruit, Leave, Start Run, Heads, Tails, Skip, Back. Case-insensitive.")]
        public string ButtonName;
        public AudioClip Click;
        public AudioClip Hover;
    }

    [Header("Per-button sounds (override the sounds above for the named button)")]
    public ButtonSfx[] ButtonSounds;

    public ButtonSfx FindButtonSfx(string buttonObjectName)
    {
        if (ButtonSounds == null || string.IsNullOrEmpty(buttonObjectName)) return null;
        string label = buttonObjectName.EndsWith("Button") ? buttonObjectName.Substring(0, buttonObjectName.Length - 6) : buttonObjectName;
        foreach (var entry in ButtonSounds)
            if (entry != null && string.Equals(entry.ButtonName, label, System.StringComparison.OrdinalIgnoreCase)) return entry;
        return null;
    }

    public AudioClip GetClip(UISound sound)
    {
        switch (sound)
        {
            case UISound.Click: return ClickSfx;
            case UISound.Back: return BackSfx;
            case UISound.Select: return SelectSfx;
            case UISound.Locked: return LockedSfx;
            case UISound.StartRun: return StartRunSfx;
            case UISound.PartyJoin: return PartyJoinSfx;
            case UISound.Replace: return ReplaceSfx;
            case UISound.Error: return ErrorSfx;
            default: return null;
        }
    }

    private static UITheme cached;

    public static UITheme Instance
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<UITheme>("UITheme");
                if (cached == null) cached = CreateInstance<UITheme>(); // defaults
            }
            return cached;
        }
    }
}
