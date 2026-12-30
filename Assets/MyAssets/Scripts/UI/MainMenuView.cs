using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Behaviour for the MainMenu scene's UI. The objects are real scene objects (built once with
// Tools > UI > Main Menu > Build, then edited freely in the editor); this only wires the buttons.
public class MainMenuView : MonoBehaviour
{
    public Button StartButton;
    public Button ItemsButton;
    public Button QuitButton;
    public ItemsMenuView ItemsMenu;
    public string StartScene = "CharacterSelect";

    private void Awake()
    {
        if (StartButton != null) StartButton.onClick.AddListener(() => SceneManager.LoadScene(StartScene));
        if (ItemsButton != null) ItemsButton.onClick.AddListener(() => { if (ItemsMenu != null) ItemsMenu.Open(); });
        if (QuitButton != null) QuitButton.onClick.AddListener(Application.Quit);
    }
}
