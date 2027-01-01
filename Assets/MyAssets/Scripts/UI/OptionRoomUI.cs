using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared screen for rooms that show a title and a vertical list of options plus a Leave button
// (Sacrifice, Blessing, Ambush). The layout is real scene objects (Tools > UI > Option Rooms > Build);
// this only fills the title and the option buttons.
public abstract class OptionRoomUI : MonoBehaviour
{
    protected static UITheme Theme => UITheme.Instance;

    [Header("Scene references")]
    [Tooltip("Canvas object, hidden until the room opens")]
    public GameObject Root;
    public TMP_Text TitleText;
    public RectTransform OptionList;
    public CardView OptionPrefab;
    public CardView LeavePrefab;
    [Range(0.2f, 1f)] public float SubtitleScale = 0.6f;

    private System.Action onClosed;

    protected RewardTargetPicker Picker => RewardTargetPicker.Instance;

    protected virtual void Awake()
    {
        if (Root != null) Root.SetActive(false);
    }

    protected void Show(string title, string subtitle, System.Action onDone)
    {
        onClosed = onDone;
        TitleText.text = $"{title}\n<size={SubtitleScale * 100f:0}%>{subtitle}</size>";
        foreach (Transform child in OptionList) Destroy(child.gameObject);
        Root.SetActive(true);
    }

    protected Button AddOption(string label)
    {
        var card = Instantiate(OptionPrefab, OptionList);
        card.Label.text = label;
        return card.Button;
    }

    protected void AddLeave()
    {
        var card = Instantiate(LeavePrefab, OptionList);
        card.Button.onClick.AddListener(Close);
    }

    protected void SetVisible(bool visible) => Root.SetActive(visible);

    protected void Close()
    {
        Root.SetActive(false);
        var done = onClosed;
        onClosed = null;
        done?.Invoke();
    }
}
