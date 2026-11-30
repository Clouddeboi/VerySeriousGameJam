using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the whole character selection screen in code, so the scene only needs this one component.
public class CharacterSelectUI : MonoBehaviour
{
    public string GameSceneName = "Game";
    public string MainMenuSceneName = "MainMenu";

    private UITheme theme;

    private class Card
    {
        public Character Character;
        public Image Background;
        public bool Unlocked;
    }

    private readonly List<Card> cards = new List<Card>();
    private Character selected;
    private Image portrait;
    private TMP_Text infoText;
    private TMP_Text startLabel;
    private Button startButton;

    private void Start()
    {
        theme = UITheme.Instance;
        if (Camera.main == null)
        {
            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.ScreenBackgroundColor;
        }

        RuntimeUI.EnsureEventSystem();
        Build();

        var roster = CharacterRoster.Instance;
        Select(RunSetup.SelectedCharacter != null && CharacterUnlocks.IsUnlocked(RunSetup.SelectedCharacter)
            ? RunSetup.SelectedCharacter
            : roster?.DefaultUnlocked);
    }

    private void Build()
    {
        var canvas = RuntimeUI.CreateCanvas("CharacterSelectCanvas", 0);
        canvas.transform.SetParent(transform, false);

        var root = RuntimeUI.CreatePanel(canvas.transform, "Background",
            theme.ScreenBackground != null ? Color.white : theme.ScreenBackgroundColor, theme.ScreenBackground);
        RuntimeUI.Stretch(root);

        var title = RuntimeUI.CreateText(root, "Choose Your Hero", 64f, TextAlignmentOptions.Center);
        RuntimeUI.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1200f, 90f));

        var grid = RuntimeUI.CreatePanel(root, "CharacterGrid", Color.clear);
        RuntimeUI.Anchor(grid, new Vector2(0f, 0.5f), new Vector2(60f, -30f), new Vector2(980f, 760f));
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(220f, 110f);
        layout.spacing = new Vector2(16f, 16f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
        layout.childAlignment = TextAnchor.UpperLeft;

        var roster = CharacterRoster.Instance;
        if (roster != null && roster.Characters != null)
            foreach (var character in roster.Characters)
                if (character != null) CreateCard(grid, character);

        var info = RuntimeUI.CreatePanel(root, "InfoPanel",
            theme.PanelSprite != null ? Color.white : theme.PanelColor, theme.PanelSprite);
        RuntimeUI.Anchor(info, new Vector2(1f, 0.5f), new Vector2(-60f, -30f), new Vector2(760f, 760f));

        var portraitRt = RuntimeUI.CreatePanel(info, "Portrait", theme.PortraitFrameColor, theme.PortraitFrameSprite);
        RuntimeUI.Anchor(portraitRt, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(260f, 260f));
        portrait = portraitRt.GetComponent<Image>();
        portrait.preserveAspect = true;

        infoText = RuntimeUI.CreateText(info, "", 30f, TextAlignmentOptions.TopLeft);
        RuntimeUI.Anchor(infoText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(700f, 440f));
        infoText.enableWordWrapping = true;

        startButton = RuntimeUI.CreateButton(root, "Start Run", new Vector2(360f, 90f), theme.ConfirmButtonColor, 40f, null, UISound.StartRun);
        RuntimeUI.Anchor(startButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(-60f, 30f), new Vector2(360f, 90f));
        startButton.onClick.AddListener(StartRun);
        startLabel = startButton.GetComponentInChildren<TMP_Text>();
        startLabel.enableAutoSizing = true;
        startLabel.fontSizeMin = 18f;
        startLabel.fontSizeMax = 40f;

        var back = RuntimeUI.CreateButton(root, "Main Menu", new Vector2(260f, 90f), theme.CancelButtonColor, 36f, null, UISound.Back);
        RuntimeUI.Anchor(back.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(60f, 30f), new Vector2(260f, 90f));
        back.onClick.AddListener(() => SceneManager.LoadScene(MainMenuSceneName));
    }

    private void CreateCard(Transform parent, Character character)
    {
        bool unlocked = CharacterUnlocks.IsUnlocked(character);
        string role = character.Role != null ? character.Role.RoleName : "";
        string label = unlocked
            ? $"{character.CharacterName}\n<size=60%>{role}</size>"
            : $"???\n<size=60%>Locked</size>";

        var button = RuntimeUI.CreateButton(parent, label, new Vector2(220f, 110f),
            unlocked ? theme.CardColor : theme.CardLockedColor, 30f, theme.CardSprite, UISound.Select);
        button.interactable = unlocked; // locked characters can't be selected

        var card = new Card { Character = character, Background = button.GetComponent<Image>(), Unlocked = unlocked };
        cards.Add(card);

        if (!unlocked)
        {
            var text = button.GetComponentInChildren<TMP_Text>();
            text.color = theme.CardLockedTextColor;
            return;
        }

        button.onClick.AddListener(() => Select(character));
    }

    private void Select(Character character)
    {
        if (character == null || !CharacterUnlocks.IsUnlocked(character)) return;

        selected = character;
        foreach (var card in cards)
            card.Background.color = !card.Unlocked ? theme.CardLockedColor : (card.Character == selected ? theme.CardSelectedColor : theme.CardColor);

        portrait.sprite = character.Portrait;
        portrait.enabled = character.Portrait != null;
        infoText.text = RuntimeUI.DescribeCharacter(character);
        startLabel.text = $"Start Run as {character.CharacterName}";
        startButton.interactable = true;
    }

    private void StartRun()
    {
        if (selected == null || !CharacterUnlocks.IsUnlocked(selected)) return;

        RunSetup.SelectedCharacter = selected;
        SceneManager.LoadScene(GameSceneName);
    }
}
