using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Chips and coins raining down both sides of the screen while the rewards are open.
// Drawn on its own overlay canvas above every other UI, so nothing renders over it.
public static class RewardRain
{
    private const int SortingOrder = 500;
    private static RainHost host;

    public static void Play()
    {
        if (!Application.isPlaying) return;
        Stop();

        var canvas = RuntimeUI.CreateCanvas("RewardRain", SortingOrder);
        Object.DontDestroyOnLoad(canvas.gameObject);
        host = canvas.gameObject.AddComponent<RainHost>();
        host.Init((RectTransform)canvas.transform);
    }

    // Stops spawning; chips already falling finish, then the canvas removes itself
    public static void Stop()
    {
        if (host == null) return;
        host.emitting = false;
        host = null;
    }

    // Small fan of chips shot outwards from two screen points (jackpot text ends)
    public static void Burst(Vector2 leftScreen, Vector2 rightScreen, int count = 8)
    {
        if (!Application.isPlaying) return;
        var canvas = RuntimeUI.CreateCanvas("RewardRainBurst", SortingOrder);
        var b = canvas.gameObject.AddComponent<BurstHost>();
        b.Init((RectTransform)canvas.transform, leftScreen, rightScreen, count);
    }

    private class BurstHost : MonoBehaviour
    {
        private const float Life = 0.9f, Gravity = 1400f;
        private RectTransform[] rts;
        private Image[] images;
        private Vector2[] vel;
        private float age;

        public void Init(RectTransform area, Vector2 leftScreen, Vector2 rightScreen, int count)
        {
            var theme = UITheme.Instance;
            var sprites = theme.RainSprites != null && theme.RainSprites.Length > 0
                ? theme.RainSprites
                : new[] { theme.CoinHeadsSprite, theme.CoinTailsSprite };
            float size = area.rect.height * theme.RainSize * 0.6f;

            rts = new RectTransform[count * 2];
            images = new Image[count * 2];
            vel = new Vector2[count * 2];
            for (int side = 0; side < 2; side++)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(area, side == 0 ? leftScreen : rightScreen, null, out var local);
                for (int i = 0; i < count; i++)
                {
                    int k = side * count + i;
                    var go = new GameObject("Chip", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(area, false);
                    var img = go.GetComponent<Image>();
                    img.raycastTarget = false;
                    img.preserveAspect = true;
                    img.sprite = sprites[Random.Range(0, sprites.Length)];
                    var rt = (RectTransform)go.transform;
                    rt.sizeDelta = Vector2.one * size * Random.Range(0.7f, 1.2f);
                    rt.anchoredPosition = local;
                    rts[k] = rt;
                    images[k] = img;
                    // Outwards: left side fires left, right side fires right, with an upward spread
                    float angle = Random.Range(-35f, 55f) * Mathf.Deg2Rad;
                    float speed = Random.Range(500f, 900f);
                    vel[k] = new Vector2(Mathf.Cos(angle) * (side == 0 ? -1f : 1f), Mathf.Sin(angle)) * speed;
                }
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            age += dt;
            for (int k = 0; k < rts.Length; k++)
            {
                vel[k].y -= Gravity * dt;
                rts[k].anchoredPosition += vel[k] * dt;
                rts[k].Rotate(0f, 0f, 360f * dt * (k % 2 == 0 ? 1f : -1f));
                var c = images[k].color;
                c.a = Mathf.Clamp01(1f - age / Life);
                images[k].color = c;
            }
            if (age >= Life) Destroy(gameObject);
        }
    }

    private class RainHost : MonoBehaviour
    {
        private class Chip
        {
            public RectTransform rt;
            public Image image;
            public float speed, spin;
            public bool active;
        }

        public bool emitting = true;
        private RectTransform area;
        private readonly List<Chip> chips = new List<Chip>();
        private float spawnCarry;

        public void Init(RectTransform rect) => area = rect;

        private void Update()
        {
            var theme = UITheme.Instance;
            float dt = Time.unscaledDeltaTime;
            float width = area.rect.width, height = area.rect.height;
            float size = height * theme.RainSize;

            if (emitting)
            {
                spawnCarry += theme.RainRate * dt;
                while (spawnCarry >= 1f)
                {
                    spawnCarry -= 1f;
                    Spawn(theme, width, height, size);
                }
            }

            int alive = 0;
            foreach (var chip in chips)
            {
                if (!chip.active) continue;
                var p = chip.rt.anchoredPosition;
                p.y -= chip.speed * dt;
                chip.rt.anchoredPosition = p;
                chip.rt.Rotate(0f, 0f, chip.spin * dt);
                if (p.y < -size) { chip.active = false; chip.rt.gameObject.SetActive(false); }
                else alive++;
            }

            if (!emitting && alive == 0) Destroy(gameObject);
        }

        private void Spawn(UITheme theme, float width, float height, float size)
        {
            var sprites = theme.RainSprites != null && theme.RainSprites.Length > 0
                ? theme.RainSprites
                : new[] { theme.CoinHeadsSprite, theme.CoinTailsSprite };
            Sprite sprite = sprites[Random.Range(0, sprites.Length)];
            if (sprite == null) return;

            Chip chip = null;
            foreach (var c in chips) if (!c.active) { chip = c; break; }
            if (chip == null)
            {
                var go = new GameObject("Chip", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(area, false);
                chip = new Chip { rt = (RectTransform)go.transform, image = go.GetComponent<Image>() };
                chip.image.raycastTarget = false;
                chip.image.preserveAspect = true;
                chip.rt.anchorMin = chip.rt.anchorMax = Vector2.zero;
                chips.Add(chip);
            }

            // Each strip hugs one side of the screen
            float strip = width * theme.RainWidth;
            float x = Random.value < 0.5f ? Random.Range(0f, strip) : Random.Range(width - strip, width);
            float s = size * Random.Range(0.7f, 1.2f);
            chip.image.sprite = sprite;
            chip.rt.sizeDelta = new Vector2(s, s);
            chip.rt.anchoredPosition = new Vector2(x, height + s);
            chip.rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            chip.speed = (height + s * 2f) / Mathf.Max(0.1f, theme.RainLifetime) * Random.Range(0.8f, 1.2f);
            chip.spin = Random.Range(-200f, 200f);
            chip.active = true;
            chip.rt.gameObject.SetActive(true);
        }
    }
}
