using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Everything a tooltip can show. Leave fields empty to omit them.
public struct TooltipData
{
    public string Title;
    public Sprite Icon;
    public Color? TitleColor;
    public string Description;
    public string Values;      // e.g. "+10% gold, 2 turns"
    public string Duration;    // e.g. "2 turns remaining"
    public string Condition;   // activation requirement of conditional items

    public bool IsEmpty => string.IsNullOrEmpty(Title) && string.IsNullOrEmpty(Description)
        && string.IsNullOrEmpty(Values) && string.IsNullOrEmpty(Duration) && string.IsNullOrEmpty(Condition);
}

// Put on any UI element (including ones created at runtime) to give it a tooltip:
//   TooltipTarget.Attach(gameObject, () => new TooltipData { Title = "...", Description = "..." });
// The provider runs on hover, so values such as remaining turns are always current.
// The element needs a Graphic with Raycast Target enabled to receive hover.
public class TooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Func<TooltipData> provider;

    public static TooltipTarget Attach(GameObject go, Func<TooltipData> provider)
    {
        var target = go.GetComponent<TooltipTarget>();
        if (target == null) target = go.AddComponent<TooltipTarget>();
        target.provider = provider;
        return target;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (provider != null) TooltipManager.Show(this, provider);
    }

    public void OnPointerExit(PointerEventData eventData) => TooltipManager.Hide(this);
    private void OnDisable() => TooltipManager.Hide(this);
}

// Same as TooltipTarget but for world objects (sprites with a Collider2D) via OnMouseEnter/Exit.
public class WorldTooltipTarget : MonoBehaviour
{
    private Func<TooltipData> provider;

    public static WorldTooltipTarget Attach(GameObject go, Func<TooltipData> provider)
    {
        var target = go.GetComponent<WorldTooltipTarget>();
        if (target == null) target = go.AddComponent<WorldTooltipTarget>();
        target.provider = provider;
        return target;
    }

    private void OnMouseEnter()
    {
        if (provider != null && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            TooltipManager.Show(this, provider);
    }

    private void OnMouseExit() => TooltipManager.Hide(this);
    private void OnDisable() => TooltipManager.Hide(this);
}

// One shared tooltip for the whole game. Created automatically, no scene setup.
public class TooltipManager : MonoBehaviour
{
    private static TooltipManager instance;
    private static UITheme Theme => UITheme.Instance;

    private Behaviour owner;
    private Func<TooltipData> provider;
    private float showAt;
    private bool visible;
    private Vector2 lastMouse;

    private Canvas canvas;
    private RectTransform panel;
    private Image icon;
    private TMP_Text title, body;

    private static TooltipManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("TooltipManager");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<TooltipManager>();
            }
            return instance;
        }
    }

    public static void Show(Behaviour target, Func<TooltipData> data)
    {
        var m = Instance;
        m.owner = target;
        m.provider = data;
        m.showAt = Time.unscaledTime + Theme.TooltipDelay;
        m.lastMouse = new Vector2(float.NaN, float.NaN);
    }

    public static void Hide(Behaviour target)
    {
        if (instance == null || instance.owner != target) return;
        instance.HideNow();
    }

    private void HideNow()
    {
        owner = null;
        provider = null;
        visible = false;
        if (canvas != null) canvas.gameObject.SetActive(false);
    }

    private float nextRefresh;

    private void Update()
    {
        if (owner == null) return;
        // The target can be destroyed or hidden without an exit event
        if (!owner.isActiveAndEnabled) { HideNow(); return; }

        if (!visible)
        {
            if (Time.unscaledTime < showAt) return;
            if (!Fill(provider())) { HideNow(); return; }
            visible = true;
            canvas.gameObject.SetActive(true);
            nextRefresh = Time.unscaledTime + 0.2f;
        }
        else if (provider != null && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.2f;
            Fill(provider()); // keeps durations and HP live while hovering
        }

        Vector2 mouse = Input.mousePosition;
        if (mouse != lastMouse) { lastMouse = mouse; Place(mouse); }
    }

    private string lastText;

    private bool Fill(TooltipData d)
    {
        if (d.IsEmpty) return false;
        if (canvas == null) Build();

        var sb = new StringBuilder();
        Append(sb, d.Description, null);
        Append(sb, d.Values, Theme.TooltipValuesColor);
        Append(sb, d.Duration, Theme.TooltipDurationColor);
        if (!string.IsNullOrEmpty(d.Condition))
            Append(sb, $"<b>{Theme.TooltipConditionLabel}</b> {d.Condition}", Theme.TooltipConditionColor);

        string titleText = d.Title ?? "";
        string key = titleText + "\n" + sb;
        if (key == lastText && visible) return true;
        lastText = key;

        title.text = titleText;
        title.color = d.TitleColor ?? Theme.TooltipTitleColor;
        title.gameObject.SetActive(titleText.Length > 0);
        body.text = sb.ToString();
        body.gameObject.SetActive(sb.Length > 0);
        icon.sprite = d.Icon;
        icon.gameObject.SetActive(d.Icon != null);

        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        lastMouse = new Vector2(float.NaN, float.NaN);
        return true;
    }

    private static void Append(StringBuilder sb, string text, Color? color)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (sb.Length > 0) sb.Append('\n');
        if (color.HasValue) sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(color.Value)).Append('>').Append(text).Append("</color>");
        else sb.Append(text);
    }

    // Top-left corner follows the cursor; flips to the other side of it near screen edges
    private void Place(Vector2 mouse)
    {
        float scale = canvas.scaleFactor;
        Vector2 size = panel.rect.size * scale;
        Vector2 offset = Theme.TooltipOffset * scale;

        float x = mouse.x + offset.x;
        float y = mouse.y - offset.y;                 // panel hangs below-right of cursor
        if (x + size.x > Screen.width) x = mouse.x - offset.x - size.x;
        if (y - size.y < 0f) y = mouse.y + offset.y + size.y;
        x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - size.x));
        y = Mathf.Clamp(y, Mathf.Min(size.y, Screen.height), Screen.height);

        panel.position = new Vector3(x, y, 0f);
    }

    private void Build()
    {
        canvas = RuntimeUI.CreateCanvas("TooltipCanvas", 500);
        canvas.transform.SetParent(transform, false);
        canvas.GetComponent<GraphicRaycaster>().enabled = false; // never blocks the pointer, so no flicker
        canvas.gameObject.SetActive(false);

        panel = RuntimeUI.CreatePanel(canvas.transform, "Tooltip", Theme.TooltipBackgroundColor, Theme.TooltipBackgroundSprite);
        panel.GetComponent<Image>().raycastTarget = false;
        panel.anchorMin = panel.anchorMax = Vector2.zero;
        panel.pivot = new Vector2(0f, 1f);
        panel.sizeDelta = new Vector2(Theme.TooltipWidth, 0f);

        var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        int pad = Mathf.RoundToInt(Theme.TooltipPadding);
        layout.padding = new RectOffset(pad, pad, pad, pad);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var header = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
        header.SetParent(panel, false);
        var hl = header.GetComponent<HorizontalLayoutGroup>();
        hl.spacing = 8f;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = true;
        hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = false;

        var iconRt = RuntimeUI.CreatePanel(header, "Icon", Color.white);
        icon = iconRt.GetComponent<Image>();
        icon.raycastTarget = false;
        icon.preserveAspect = true;
        var le = iconRt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.preferredHeight = Theme.TooltipIconSize;

        title = RuntimeUI.CreateText(header, "", Theme.TooltipTitleSize, TextAlignmentOptions.MidlineLeft, Theme.TooltipTitleColor);
        title.fontStyle = FontStyles.Bold;
        title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        body = RuntimeUI.CreateText(panel, "", Theme.TooltipBodySize, TextAlignmentOptions.TopLeft);
        body.richText = true;
        if (Theme.TooltipFont != null)
        {
            title.font = Theme.TooltipFont;
            body.font = Theme.TooltipFont;
        }
    }
}
