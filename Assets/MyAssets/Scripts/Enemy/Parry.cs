using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum ParryMode { Normal, Unparryable, PerfectOnly }
public enum ParryResult { Fail, Good, Perfect }

// Timing skill check for enemy attacks: a big circle shrinks onto a target circle over the party member,
// and Space must be pressed as they meet. Runs in real time and needs no scene object.
public static class Parry
{
    private static Sprite generatedRing;

    public static IEnumerator Run(PartyMember target, Action<ParryResult> onDone)
    {
        var theme = UITheme.Instance;
        var cam = Camera.main;
        if (theme == null || cam == null || target == null) { onDone(ParryResult.Fail); yield break; }

        var canvas = RuntimeUI.CreateCanvas("ParryCanvas", 300);
        Sprite ring = theme.ParryRingSprite != null ? theme.ParryRingSprite : GetGeneratedRing();

        float outer = Mathf.Max(20f, theme.ParryOuterSize);
        float speed = Mathf.Max(1f, theme.ParryShrinkSpeed);
        // Always inside the big circle, so the time to match varies with the target's size
        float maxTarget = Mathf.Min(theme.ParryTargetSize.y, outer * 0.9f);
        float minTarget = Mathf.Min(theme.ParryTargetSize.x, maxTarget);
        float targetSize = UnityEngine.Random.Range(minTarget, maxTarget);
        var targetImg = MakeRing(canvas.transform, ring, theme.ParryTargetColor);
        var shrinkImg = MakeRing(canvas.transform, ring, theme.ParryShrinkColor);
        shrinkImg.gameObject.SetActive(false);
        targetImg.rectTransform.sizeDelta = Vector2.one * targetSize;

        Vector3 anchor = target.SpriteRenderer != null ? target.SpriteRenderer.bounds.center : target.transform.position;
        Vector3 screen = cam.WorldToScreenPoint(anchor);
        targetImg.rectTransform.position = screen;
        shrinkImg.rectTransform.position = screen;

        // Telegraph: only the target circle, presses are ignored
        for (float t = 0f; t < theme.ParryTelegraph; t += Time.unscaledDeltaTime) yield return null;

        shrinkImg.rectTransform.sizeDelta = Vector2.one * outer;
        shrinkImg.gameObject.SetActive(true);
        float duration = (outer - targetSize) / speed;
        float end = duration + theme.ParryGoodWindow;
        var result = ParryResult.Fail;

        for (float t = 0f; t < end; t += Time.unscaledDeltaTime)
        {
            shrinkImg.rectTransform.sizeDelta = Vector2.one * Mathf.Max(0f, outer - speed * t);
            if (Input.GetKeyDown(KeyCode.Space))
            {
                float error = Mathf.Abs(t - duration);
                result = error <= theme.ParryPerfectWindow ? ParryResult.Perfect
                    : error <= theme.ParryGoodWindow ? ParryResult.Good
                    : ParryResult.Fail;
                break;
            }
            yield return null;
        }

        // Brief result flash on both circles
        Color c = result == ParryResult.Perfect ? theme.ParryPerfectColor
            : result == ParryResult.Good ? theme.ParryGoodColor : theme.ParryFailColor;
        targetImg.color = c;
        shrinkImg.color = c;
        for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime) yield return null;

        UnityEngine.Object.Destroy(canvas.gameObject);
        onDone(result);
    }

    private static Image MakeRing(Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject("ParryRing", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Sprite GetGeneratedRing()
    {
        if (generatedRing != null) return generatedRing;

        const int size = 128;
        const float thickness = 5f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float radius = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
            float a = Mathf.Clamp01(Mathf.Min(d - (radius - thickness), radius - d) + 0.5f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        generatedRing = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return generatedRing;
    }
}
