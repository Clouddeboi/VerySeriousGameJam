using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Small helpers for the UIs that are built in code (character select, recruitment)
public static class RuntimeUI
{
    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null) es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
        // The legacy module throws when the old input manager is disabled, so always swap it out
        var legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy != null) Object.Destroy(legacy);
        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
        {
            var module = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
#else
        if (es.GetComponent<BaseInputModule>() == null) es.gameObject.AddComponent<StandaloneInputModule>();
#endif
    }

    public static RectTransform CreatePanel(Transform parent, string name, Color color, Sprite sprite = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced; // 9-slice if the sprite has borders, otherwise behaves like simple
        }
        return go.GetComponent<RectTransform>();
    }

    public static TMP_Text CreateText(Transform parent, string text, float size, TextAlignmentOptions align, Color? color = null)
    {
        var theme = UITheme.Instance;
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (theme.Font != null) tmp.font = theme.Font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = color ?? theme.TextColor;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button CreateButton(Transform parent, string label, Vector2 size, Color color, float fontSize = 32f, Sprite sprite = null, UISound sound = UISound.Click)
    {
        var theme = UITheme.Instance;
        var rt = CreatePanel(parent, label + "Button", color, sprite != null ? sprite : theme.ButtonSprite);
        rt.sizeDelta = size;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = rt.GetComponent<Image>();

        var text = CreateText(rt, label, fontSize, TextAlignmentOptions.Center, theme.ButtonTextColor);
        Stretch(text.rectTransform);
        UIButtonFeedback.Attach(button, sound);
        return button;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public static string DescribeCharacter(Character c)
    {
        if (c == null) return "";

        var sb = new StringBuilder();
        sb.AppendLine($"<b>{c.CharacterName}</b>");
        sb.AppendLine($"Role: {(c.Role != null ? c.Role.RoleName : "-")}");
        sb.AppendLine($"Weapon: {(c.WeaponLock != null ? c.WeaponLock.DisplayName : "Random")}");
        sb.AppendLine($"HP: {ItemEffects.MaxHP(c)}   Damage x{ItemEffects.DamageMultiplier(c):0.##}   Heal x{c.HealMultiplier:0.##}   Defense {ItemEffects.Defense(c) * 100f:0.#}%");

        if (!string.IsNullOrWhiteSpace(c.Description))
            sb.AppendLine().AppendLine(c.Description);

        if (c.Passives != null)
            foreach (var p in c.Passives)
                if (p != null) sb.AppendLine().AppendLine($"<b>{p.PassiveName}</b>: {p.Description}");

        return sb.ToString();
    }
}
