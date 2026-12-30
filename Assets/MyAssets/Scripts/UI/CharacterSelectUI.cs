using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Character selection screen. The layout is real scene objects (Tools > UI > Character Select > Build);
// this only fills the character cards and handles selection.
public class CharacterSelectUI : MonoBehaviour
{
    public string GameSceneName = "Game";
    public string MainMenuSceneName = "MainMenu";

    [Header("Scene references")]
    public RectTransform CardGrid;
    public CardView CardPrefab;
    public Image Portrait;
    public TMP_Text InfoText;
    public Button StartButton;
    public TMP_Text StartLabel;
    public Button BackButton;

    [Header("Card colours")]
    public Color CardColor = Color.white;
    public Color CardSelectedColor = Color.white;
    public Color CardLockedColor = Color.gray;
    public Color CardLockedTextColor = Color.gray;

    private class Card
    {
        public Character Character;
        public CardView View;
        public bool Unlocked;
    }

    private readonly List<Card> cards = new List<Card>();
    private Character selected;

    private void Start()
    {
        if (CardGrid == null)
        {
            Debug.LogError("[CharacterSelect] UI not built. Run Tools > UI > Character Select > Build and save the scene.");
            return;
        }

        var roster = CharacterRoster.Instance;
        if (roster != null && roster.Characters != null)
            foreach (var character in roster.Characters)
                if (character != null) CreateCard(character);

        StartButton.onClick.AddListener(StartRun);
        BackButton.onClick.AddListener(() => SceneManager.LoadScene(MainMenuSceneName));

        Select(RunSetup.SelectedCharacter != null && CharacterUnlocks.IsUnlocked(RunSetup.SelectedCharacter)
            ? RunSetup.SelectedCharacter
            : roster?.DefaultUnlocked);
    }

    private void CreateCard(Character character)
    {
        bool unlocked = CharacterUnlocks.IsUnlocked(character);
        string role = character.Role != null ? character.Role.RoleName : "";
        var view = Instantiate(CardPrefab, CardGrid);
        view.name = character.CharacterName;
        view.Label.text = unlocked
            ? $"{character.CharacterName}\n<size=60%>{role}</size>"
            : $"???\n<size=60%>Locked</size>";
        view.Background.color = unlocked ? CardColor : CardLockedColor;
        view.Button.interactable = unlocked; // locked characters can't be selected
        cards.Add(new Card { Character = character, View = view, Unlocked = unlocked });

        if (!unlocked) view.Label.color = CardLockedTextColor;
        else view.Button.onClick.AddListener(() => Select(character));
    }

    private void Select(Character character)
    {
        if (character == null || !CharacterUnlocks.IsUnlocked(character)) return;

        selected = character;
        foreach (var card in cards)
            card.View.Background.color = !card.Unlocked ? CardLockedColor : (card.Character == selected ? CardSelectedColor : CardColor);

        Portrait.sprite = character.Portrait;
        Portrait.enabled = character.Portrait != null;
        InfoText.text = RuntimeUI.DescribeCharacter(character);
        StartLabel.text = $"Start Run as {character.CharacterName}";
        StartButton.interactable = true;
    }

    private void StartRun()
    {
        if (selected == null || !CharacterUnlocks.IsUnlocked(selected)) return;

        RunSetup.SelectedCharacter = selected;
        SceneManager.LoadScene(GameSceneName);
    }
}
