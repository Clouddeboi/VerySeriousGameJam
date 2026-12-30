using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the main menu in code (title + Start / Items / Quit) when the MainMenu scene loads and hides the
// old scene-authored canvas, so the scene needs no setup. Delete the old "Canvas" from the scene when happy.
public class MainMenuUI : MonoBehaviour
{
    private const string MainMenuScene = "MainMenu";
    private static UITheme Theme => UITheme.Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded += (scene, _) => CreateFor(scene);
        CreateFor(SceneManager.GetActiveScene());
    }

    private static void CreateFor(Scene scene)
    {
        if (scene.name != MainMenuScene || FindFirstObjectByType<MainMenuUI>() != null) return;
        new GameObject("MainMenuUI").AddComponent<MainMenuUI>();
    }

    private void Start()
    {
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (canvas.transform.root == canvas.transform && canvas.transform.Find("MainMenuHolder") != null)
                canvas.gameObject.SetActive(false);

        var items = gameObject.AddComponent<ItemsMenuUI>();

        var canvasUI = RuntimeUI.CreateCanvas("MainMenuCanvas", 0);
        canvasUI.transform.SetParent(transform, false);
        RuntimeUI.EnsureEventSystem();

        var title = RuntimeUI.CreateText(canvasUI.transform, Theme.MainMenuTitle, Theme.MainMenuTitleSize, TextAlignmentOptions.Center, Theme.MainMenuTitleColor);
        if (Theme.MainMenuTitleFont != null) title.font = Theme.MainMenuTitleFont;
        RuntimeUI.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -Theme.MainMenuTitleTopOffset), new Vector2(1500f, 300f));

        var column = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
        column.transform.SetParent(canvasUI.transform, false);
        var rt = (RectTransform)column.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, Theme.MainMenuButtonsTopOffset);
        rt.sizeDelta = Theme.StartButton.Size;
        var layout = column.GetComponent<VerticalLayoutGroup>();
        layout.spacing = Theme.MainMenuButtonSpacing;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperCenter;

        AddButton(column.transform, Theme.StartButton, () => SceneManager.LoadScene("CharacterSelect"));
        AddButton(column.transform, Theme.ItemsButton, items.Open);
        AddButton(column.transform, Theme.QuitButton, Application.Quit);
    }

    private static void AddButton(Transform parent, MenuButtonStyle style, UnityEngine.Events.UnityAction onClick)
    {
        var button = RuntimeUI.CreateButton(parent, style.Label, style.Size, style.Color, style.FontSize, style.Sprite);
        var label = button.GetComponentInChildren<TMP_Text>();
        label.color = style.TextColor;
        if (style.Font != null) label.font = style.Font;
        var element = button.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = style.Size.x;
        element.preferredHeight = style.Size.y;
        button.onClick.AddListener(onClick);
    }
}
