using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Rarity border plus a black-cover reveal for an item button (item rewards and the Black Market).
// Show() only draws the finished border; Sequence() hides the items and reveals them one at a time.
public class ItemReveal : MonoBehaviour
{
    private Image target, border, cover;
    private Outline outline;
    private TMP_Text[] texts;
    private Color color;
    private Rarity rarity;

    public static ItemReveal For(Image target, params TMP_Text[] texts)
    {
        var reveal = target.GetComponent<ItemReveal>();
        if (reveal == null) reveal = target.gameObject.AddComponent<ItemReveal>();
        reveal.target = target;
        reveal.texts = texts;
        return reveal;
    }

    public void Show(Rarity r)
    {
        rarity = r;
        color = UITheme.Instance.GetRarityColor(r);
        EnsureParts();
        cover.gameObject.SetActive(false);
        SetTextAlpha(1f);
        ApplyBorder(1f);
    }

    public void Hide()
    {
        EnsureParts();
        border.gameObject.SetActive(false);
        outline.enabled = false;
        cover.gameObject.SetActive(false);
        SetTextAlpha(1f);
    }

    private void Prepare()
    {
        cover.color = Color.black;
        cover.gameObject.SetActive(true);
        SetTextAlpha(0f);
        ApplyBorder(0f);
    }

    private void Finish()
    {
        cover.gameObject.SetActive(false);
        SetTextAlpha(1f);
        ApplyBorder(1f);
    }

    private void EnsureParts()
    {
        if (border != null) return;

        var b = RuntimeUI.CreatePanel(target.transform, "RarityBorder", Color.white);
        border = b.GetComponent<Image>();
        border.raycastTarget = false;
        border.type = Image.Type.Sliced;
        outline = target.gameObject.AddComponent<Outline>();

        var c = RuntimeUI.CreatePanel(target.transform, "RevealCover", Color.black);
        RuntimeUI.Stretch(c);
        cover = c.GetComponent<Image>();
        cover.raycastTarget = false;
    }

    private void SetTextAlpha(float a)
    {
        foreach (var t in texts) if (t != null) t.alpha = a;
    }

    // t = 0 is a thin transparent border, 1 the final rarity border; it flares white on the way
    private void ApplyBorder(float t)
    {
        var theme = UITheme.Instance;
        t = Mathf.Clamp01(t);
        float glow = Mathf.Sin(t * Mathf.PI) * theme.RevealGlow;
        Color c = Color.Lerp(color, Color.white, glow);
        c.a = Mathf.Clamp01(t * 2f);
        float thickness = theme.ItemBorderThickness * Mathf.Lerp(0.3f, 1f, t) * (1f + glow);

        bool useSprite = theme.ItemBorderSprite != null;
        border.gameObject.SetActive(useSprite);
        outline.enabled = !useSprite;
        if (useSprite)
        {
            border.sprite = theme.ItemBorderSprite;
            border.color = c;
            var rt = border.rectTransform;
            RuntimeUI.Stretch(rt);
            rt.offsetMin = new Vector2(-thickness, -thickness);
            rt.offsetMax = new Vector2(thickness, thickness);
        }
        else
        {
            outline.effectColor = c;
            outline.effectDistance = new Vector2(thickness, thickness);
        }
    }

    private IEnumerator Reveal(float duration, Func<bool> skip)
    {
        AudioManager.Instance?.PlayItemReveal(rarity);

        var theme = UITheme.Instance;
        var rt = (RectTransform)target.transform;
        Vector2 home = rt.anchoredPosition;

        // The build-up is all border and shake; the reveal itself is a quick fade plus a pop
        float borderTime = Mathf.Max(0.05f, duration);
        for (float t = 0f; t < borderTime && !skip(); t += Time.unscaledDeltaTime)
        {
            float p = t / borderTime;
            ApplyBorder(p);
            rt.anchoredPosition = home + UnityEngine.Random.insideUnitCircle * theme.RevealShake * p;
            yield return null;
        }
        rt.anchoredPosition = home;
        ApplyBorder(1f);

        float fade = Mathf.Max(0.01f, theme.RevealFade);
        float pop = Mathf.Max(0.01f, theme.RevealPopTime);
        for (float t = 0f; t < pop && !skip(); t += Time.unscaledDeltaTime)
        {
            float f = Mathf.Clamp01(t / fade);
            cover.color = new Color(0f, 0f, 0f, 1f - f);
            SetTextAlpha(f);
            rt.localScale = Vector3.one * (1f + (theme.RevealPopScale - 1f) * Mathf.Sin(t / pop * Mathf.PI));
            yield return null;
        }
        rt.localScale = Vector3.one;
        Finish();
    }

    // Hides every item, then reveals them one by one (higher rarity takes longer). A click or Space skips the rest.
    public static IEnumerator Sequence(List<ItemReveal> items, Action<bool> setInteractable)
    {
        var theme = UITheme.Instance;
        foreach (var r in items) r.Prepare();
        setInteractable(false);

        bool skipped = false;
        Func<bool> skip = () =>
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)) skipped = true;
            return skipped;
        };

        foreach (var r in items)
        {
            yield return r.Reveal(theme.GetRevealTime(r.rarity), skip);
            if (!skipped) yield return new WaitForSecondsRealtime(theme.RevealGap);
        }
        foreach (var r in items) r.Finish();

        // Don't let the skipping click land on a button the moment it becomes usable
        while (Input.GetMouseButton(0)) yield return null;
        setInteractable(true);
    }
}
