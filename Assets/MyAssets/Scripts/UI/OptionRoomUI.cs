using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared screen for rooms that show a title and a vertical list of options plus a Leave button
// (Sacrifice, Blessing). Built in code on first use; every size, colour and string comes from UITheme.
public abstract class OptionRoomUI : MonoBehaviour
{
    protected static UITheme Theme => UITheme.Instance;

    private GameObject panelRoot;
    private TMP_Text titleText;
    private RectTransform panelRect;
    protected RectTransform Panel => panelRect;
    private RectTransform list;
    private System.Action onClosed;

    protected RewardTargetPicker Picker { get; } = new RewardTargetPicker();

    protected void Show(string title, string subtitle, System.Action onDone)
    {
        if (panelRoot == null) Build();
        onClosed = onDone;
        titleText.text = $"{title}\n<size={Theme.RoomSubtitleScale * 100f:0}%>{subtitle}</size>";
        foreach (Transform child in list) Destroy(child.gameObject);
        panelRoot.SetActive(true);
    }

    protected Button AddOption(string label)
    {
        return RuntimeUI.CreateButton(list, label, Theme.RoomOptionButtonSize, Theme.RoomOptionColor,
            Theme.RoomOptionFontSize, null, UISound.Select);
    }

    protected Image AddImage(Vector2 size)
    {
        var rt = RuntimeUI.CreatePanel(list, "Image", Color.white);
        rt.sizeDelta = size;
        var img = rt.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    protected void AddLeave()
    {
        var leave = RuntimeUI.CreateButton(list, Theme.RoomLeaveLabel, Theme.RoomLeaveButtonSize, Theme.RoomLeaveColor,
            Theme.RoomLeaveFontSize, null, UISound.Back);
        leave.onClick.AddListener(Close);
    }

    protected void SetVisible(bool visible) => panelRoot.SetActive(visible);

    protected void Close()
    {
        panelRoot.SetActive(false);
        var done = onClosed;
        onClosed = null;
        done?.Invoke();
    }

    private void Build()
    {
        RuntimeUI.EnsureEventSystem();

        var canvas = RuntimeUI.CreateCanvas(GetType().Name + "Canvas", 50);
        canvas.transform.SetParent(transform, false);
        panelRoot = canvas.gameObject;

        var dim = RuntimeUI.CreatePanel(canvas.transform, "Dim", Theme.DimmerColor);
        RuntimeUI.Stretch(dim);

        var panel = RuntimeUI.CreatePanel(dim, "Panel", Theme.PanelSprite != null ? Color.white : Theme.PanelColor, Theme.PanelSprite);
        RuntimeUI.Stretch(panel);
        panelRect = panel;

        titleText = RuntimeUI.CreateText(panel, "", Theme.RoomTitleSize, TextAlignmentOptions.Center);
        RuntimeUI.Anchor(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -Theme.RoomTitleTopOffset), Theme.RoomTitleSizeDelta);

        list = RuntimeUI.CreatePanel(panel, "Options", Color.clear);
        RuntimeUI.Anchor(list, new Vector2(0.5f, 0.5f), Theme.RoomListOffset, Theme.RoomListSize);
        var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = Theme.RoomOptionSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
    }
}
