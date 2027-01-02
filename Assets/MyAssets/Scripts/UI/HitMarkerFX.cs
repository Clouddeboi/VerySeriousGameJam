using UnityEngine;

// Pops, spins and fades a hit marker's sprites, then destroys it. Added to the spawned marker at runtime.
public class HitMarkerFX : MonoBehaviour
{
    private SpriteRenderer[] sprites;
    private Color[] colors;
    private Vector3 baseScale;
    private float time, spin, popTime, popOvershoot, hold, fade;

    public static void Apply(GameObject go, float scale)
    {
        var fx = go.AddComponent<HitMarkerFX>();
        var theme = UITheme.Instance;
        fx.baseScale = go.transform.localScale * scale;
        fx.spin = theme.HitMarkerSpin * (Random.value < 0.5f ? -1f : 1f);
        fx.popTime = Mathf.Max(0.01f, theme.HitMarkerPopTime);
        fx.popOvershoot = theme.HitMarkerPopOvershoot;
        fx.hold = theme.HitMarkerHold;
        fx.fade = Mathf.Max(0.01f, theme.HitMarkerFadeTime);
        fx.sprites = go.GetComponentsInChildren<SpriteRenderer>();
        fx.colors = new Color[fx.sprites.Length];
        for (int i = 0; i < fx.sprites.Length; i++) fx.colors[i] = fx.sprites[i].color;
        go.transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        time += Time.unscaledDeltaTime;

        // 0 -> overshoot -> 1 over the pop time
        float p = Mathf.Clamp01(time / popTime);
        float scale = p < 0.6f
            ? Mathf.Lerp(0f, popOvershoot, p / 0.6f)
            : Mathf.Lerp(popOvershoot, 1f, (p - 0.6f) / 0.4f);
        transform.localScale = baseScale * scale;
        transform.Rotate(0f, 0f, spin * Time.unscaledDeltaTime);

        float f = 1f - Mathf.Clamp01((time - hold) / fade);
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            var c = colors[i];
            c.a *= f;
            sprites[i].color = c;
        }

        if (time >= hold + fade) Destroy(gameObject);
    }
}
