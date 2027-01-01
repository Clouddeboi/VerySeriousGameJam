using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Battle speed-up: the button cycles x1 -> x2 -> x3 -> x1, keys 1/2/3 set it directly. Speed is reset outside combat.
public class GameSpeedController : MonoBehaviour
{
    public Button SpeedButton;
    public TMP_Text SpeedLabel;

    private const string ResetKey = "Dunjo.ResetSpeedBetweenRooms";

    // Off by default: the chosen speed is kept between rooms. A settings screen can toggle this.
    public static bool ResetBetweenRooms
    {
        get => PlayerPrefs.GetInt(ResetKey, 0) == 1;
        set => PlayerPrefs.SetInt(ResetKey, value ? 1 : 0);
    }

    private const int MaxSpeed = 3;
    private int speed = 1;

    private void OnEnable()
    {
        if (SpeedButton != null) SpeedButton.onClick.AddListener(Cycle);
    }

    // Subscribed in Start so GameStateManager.Instance is guaranteed to exist
    private void Start()
    {
        GameStateManager.Instance.OnStateChanged += HandleStateChanged;
        Apply();
    }

    private void OnDisable()
    {
        if (SpeedButton != null) SpeedButton.onClick.RemoveListener(Cycle);
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null) GameStateManager.Instance.OnStateChanged -= HandleStateChanged;
        Time.timeScale = 1f;
    }

    private bool holding;

    private void Update()
    {
        if (HitStop.Active)
        {
            if (!holding) { holding = true; Time.timeScale = 0f; }
            return;
        }
        if (holding)
        {
            holding = false;
            if (!JournalUI.IsOpen) Apply();
        }

        if (!InCombat() || JournalUI.IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SetSpeed(1);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SetSpeed(2);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SetSpeed(3);
    }

    private static bool InCombat() =>
        GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Combat;

    private void Cycle()
    {
        if (!InCombat()) return;
        SetSpeed(speed % MaxSpeed + 1);
    }

    private void SetSpeed(int value)
    {
        speed = value;
        Apply();
    }

    private void HandleStateChanged(GameState state)
    {
        if (state != GameState.Combat && ResetBetweenRooms) speed = 1;
        Apply();
    }

    private void Apply()
    {
        Time.timeScale = InCombat() ? speed : 1f;
        if (SpeedLabel != null) SpeedLabel.text = $"x{speed}";
    }
}
