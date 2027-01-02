using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds the current attack as a row of icons: Weapon + Elements + Modifiers.
// Put it on an empty RectTransform above the slot machine; its children are created in code.
public class AttackIconRow : MonoBehaviour
{
    public const int WeaponGroup = 0;
    public const int ElementGroup = 1;
    public const int ModifierGroup = 2;

    private struct Entry
    {
        public int Group;
        public Sprite Sprite;
    }

    private readonly List<Entry> entries = new List<Entry>();
    private readonly List<GameObject> spawned = new List<GameObject>();
    private readonly List<GameObject> flying = new List<GameObject>();
    private RectTransform rect;

    private static UITheme Theme => UITheme.Instance;

    private void Awake()
    {
        rect = (RectTransform)transform;
        var layout = GetComponent<HorizontalLayoutGroup>();
        if (layout == null) layout = gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.spacing = Theme.AttackIconSpacing;
    }

    public void Clear()
    {
        StopAllCoroutines();
        entries.Clear();
        DestroySpawned();
        foreach (var go in flying) if (go != null) Destroy(go);
        flying.Clear();
    }

    // Adds an icon to its group and floats a copy up from fromWorld. onDone fires once it has landed.
    public void Add(Sprite sprite, int group, Vector3 fromWorld, System.Action onDone = null)
    {
        if (sprite == null) { onDone?.Invoke(); return; }

        int at = entries.Count;
        while (at > 0 && entries[at - 1].Group > group) at--;
        entries.Insert(at, new Entry { Group = group, Sprite = sprite });

        RectTransform newIcon = Rebuild(at);
        StartCoroutine(Fly(newIcon, sprite, fromWorld, onDone));
    }

    private RectTransform Rebuild(int hiddenIndex)
    {
        DestroySpawned();
        var theme = Theme;
        RectTransform hidden = null;

        for (int i = 0; i < entries.Count; i++)
        {
            if (i > 0) CreatePlus(theme);
            var img = CreateIcon(entries[i].Sprite, theme);
            if (i == hiddenIndex)
            {
                hidden = img.rectTransform;
                img.enabled = false;
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        return hidden;
    }

    private Image CreateIcon(Sprite sprite, UITheme theme)
    {
        var go = new GameObject("AttackIcon", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = theme.AttackIconSize;
        spawned.Add(go);
        return img;
    }

    private void CreatePlus(UITheme theme)
    {
        var go = new GameObject("Plus", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        if (theme.Font != null) text.font = theme.Font;
        text.text = theme.AttackPlusText;
        text.fontSize = theme.AttackPlusFontSize;
        text.color = theme.AttackPlusColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = new Vector2(theme.AttackPlusFontSize, theme.AttackIconSize.y);
        spawned.Add(go);
    }

    private IEnumerator Fly(RectTransform target, Sprite sprite, Vector3 fromWorld, System.Action onDone)
    {
        var theme = Theme;
        var go = new GameObject("AttackIconFlying", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(rect.parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = theme.AttackIconSize;
        go.transform.position = fromWorld;
        flying.Add(go);

        float t = 0f;
        float time = Mathf.Max(0.01f, theme.AttackIconFlyTime);
        while (t < time)
        {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, t / time);
            // Re-read the target each frame since earlier icons shift as the row grows
            if (target != null) go.transform.position = Vector3.Lerp(fromWorld, target.position, p);
            yield return null;
        }

        flying.Remove(go);
        Destroy(go);
        {
            var targetImage = target.GetComponent<Image>();
            if (targetImage != null) targetImage.enabled = true;
        }
        onDone?.Invoke();
    }

    public void ShowJackpot(int streak = 1)
    {
        var theme = Theme;
        var go = new GameObject("JackpotText", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        go.AddComponent<LayoutElement>().ignoreLayout = true;
        var text = go.GetComponent<TextMeshProUGUI>();
        if (theme.Font != null) text.font = theme.Font;
        text.text = streak > 1 ? string.Format(theme.JackpotStreakText, streak) : theme.JackpotText;
        text.fontSize = theme.JackpotFontSize;
        text.color = theme.JackpotColor;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = new Vector2(600f, theme.JackpotFontSize * 1.5f);
        text.rectTransform.anchoredPosition = new Vector2(0f, theme.AttackIconSize.y * 0.5f + theme.JackpotOffset);
        spawned.Add(go);
        StartCoroutine(JackpotPop(text.rectTransform, text.rectTransform.anchoredPosition, Mathf.Max(1, streak)));
        AudioManager.Instance?.PlayJackpot(streak);

        // Coins fan out from both ends of the text
        var canvas = GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3 centre = text.rectTransform.position;
        float half = text.preferredWidth * 0.5f * transform.lossyScale.x;
        RewardRain.Burst(RectTransformUtility.WorldToScreenPoint(cam, centre - new Vector3(half, 0f, 0f)),
                         RectTransformUtility.WorldToScreenPoint(cam, centre + new Vector3(half, 0f, 0f)));
    }

    private IEnumerator JackpotPop(RectTransform t, Vector2 home, int count)
    {
        var theme = Theme;
        // Centre pivot so the scale and the shake come from the middle of the text
        t.pivot = new Vector2(0.5f, 0.5f);
        t.anchoredPosition = home;

        float peak = theme.JackpotPopScale + theme.JackpotPopScalePerExtra * (count - 1);
        float shake = theme.JackpotShakeMagnitude * count;
        float pop = Mathf.Max(0.01f, theme.JackpotPopTime);

        // One pop per jackpot, each followed by a side-to-side shake
        float time;
        for (int i = 0; i < count && t != null; i++)
        {
            time = 0f;
            while (time < pop && t != null)
            {
                time += Time.deltaTime;
                float p = Mathf.Clamp01(time / pop);
                float scale = p < 0.6f
                    ? Mathf.Lerp(i == 0 ? 0f : 1f, peak, p / 0.6f)
                    : Mathf.Lerp(peak, 1f, (p - 0.6f) / 0.4f);
                t.localScale = Vector3.one * scale;
                yield return null;
            }
        }

        float shakeTime = theme.JackpotShakeTime * (1f + 0.5f * (count - 1));
        time = 0f;
        while (time < shakeTime && t != null)
        {
            time += Time.deltaTime;
            float fade = 1f - time / shakeTime;
            t.anchoredPosition = home + new Vector2(Mathf.Sin(time * 70f) * shake * fade, 0f);
            yield return null;
        }
        if (t != null)
        {
            t.localScale = Vector3.one;
            t.anchoredPosition = home;
        }
    }

    private void DestroySpawned()
    {
        foreach (var go in spawned)
            if (go != null) { go.SetActive(false); Destroy(go); }
        spawned.Clear();
    }
}
