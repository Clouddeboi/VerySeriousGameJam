using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One shared tooltip for the whole game. Instantiated from Resources/UI/Tooltip
// (Tools > UI > Tooltip > Build); look and layout are edited on that prefab.
public class TooltipManager : MonoBehaviour
{
    private static TooltipManager instance;
    private static bool missingLogged;

    [Header("Scene references")]
    public Canvas Canvas;
    public RectTransform Panel;
    public Image Icon;
    public TMP_Text Title;
    public TMP_Text Body;

    [Header("Behaviour")]
    public float Delay = 0.35f;
    public Vector2 Offset = new Vector2(16f, 16f);
    public Color TitleColor = Color.white;
    public Color ValuesColor = Color.white;
    public Color DurationColor = Color.white;
    public Color ConditionColor = Color.white;
    public string ConditionLabel = "Condition:";

    private Behaviour owner;
    private Func<TooltipData> provider;
    private float showAt;
    private bool visible;
    private Vector2 lastMouse;
    private float nextRefresh;
    private string lastText;

    private static TooltipManager Instance
    {
        get
        {
            if (instance == null)
            {
                var prefab = Resources.Load<TooltipManager>("UI/Tooltip");
                if (prefab == null)
                {
                    if (!missingLogged) Debug.LogError("[Tooltip] Prefab missing. Run Tools > UI > Tooltip > Build.");
                    missingLogged = true;
                    return null;
                }
                instance = Instantiate(prefab);
                instance.name = "Tooltip";
                DontDestroyOnLoad(instance.gameObject);
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (Canvas != null) Canvas.gameObject.SetActive(false);
    }

    public static void Show(Behaviour target, Func<TooltipData> data)
    {
        var m = Instance;
        if (m == null) return;
        m.owner = target;
        m.provider = data;
        m.showAt = Time.unscaledTime + m.Delay;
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
        if (Canvas != null) Canvas.gameObject.SetActive(false);
    }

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
            Canvas.gameObject.SetActive(true);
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

    private bool Fill(TooltipData d)
    {
        if (d.IsEmpty) return false;

        var sb = new StringBuilder();
        Append(sb, d.Description, null);
        Append(sb, d.Values, ValuesColor);
        Append(sb, d.Duration, DurationColor);
        if (!string.IsNullOrEmpty(d.Condition))
            Append(sb, $"<b>{ConditionLabel}</b> {d.Condition}", ConditionColor);

        string titleText = d.Title ?? "";
        string key = titleText + "\n" + sb;
        if (key == lastText && visible) return true;
        lastText = key;

        Title.text = titleText;
        Title.color = d.TitleColor ?? TitleColor;
        Title.gameObject.SetActive(titleText.Length > 0);
        Body.text = sb.ToString();
        Body.gameObject.SetActive(sb.Length > 0);
        Icon.sprite = d.Icon;
        Icon.gameObject.SetActive(d.Icon != null);

        LayoutRebuilder.ForceRebuildLayoutImmediate(Panel);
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
        float scale = Canvas.scaleFactor;
        Vector2 size = Panel.rect.size * scale;
        Vector2 offset = Offset * scale;

        float x = mouse.x + offset.x;
        float y = mouse.y - offset.y;                 // panel hangs below-right of cursor
        if (x + size.x > Screen.width) x = mouse.x - offset.x - size.x;
        if (y - size.y < 0f) y = mouse.y + offset.y + size.y;
        x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - size.x));
        y = Mathf.Clamp(y, Mathf.Min(size.y, Screen.height), Screen.height);

        Panel.position = new Vector3(x, y, 0f);
    }
}
