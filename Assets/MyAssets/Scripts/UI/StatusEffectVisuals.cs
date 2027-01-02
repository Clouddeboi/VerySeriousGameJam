using System.Collections.Generic;
using UnityEngine;

// Replaces the static status overlay: while the target has effects with icons, a small burst of tiny
// icons rises from its sprite and fades, repeating every few seconds.
public class StatusEffectVisual : MonoBehaviour
{
    public BuffDebuffSystem BuffDebuff;
    public Health Target;
    [Tooltip("Old static overlay. It is kept for existing prefabs but is no longer shown.")]
    public SpriteRenderer OverlayRenderer;
    [Range(0f, 1f)] public float OverlayOpacity = 0.5f;

    [Header("Particles")]
    public Vector2 BurstInterval = new Vector2(5f, 8f);
    [Tooltip("Tiny icons spawned per active effect in each burst")]
    public int ParticlesPerEffect = 5;
    public float ParticleSize = 0.25f;
    public float RiseSpeed = 0.8f;
    public float Lifetime = 1.1f;
    [Tooltip("Sideways wobble in world units")]
    public float Sway = 0.1f;
    [Range(0f, 1f)] public float ParticleOpacity = 0.9f;

    private class Particle
    {
        public SpriteRenderer Renderer;
        public float Age, Life, SwayPhase;
        public Vector3 Start;
    }

    private readonly List<Particle> live = new List<Particle>();
    private readonly Stack<Particle> pool = new Stack<Particle>();
    private readonly List<Sprite> icons = new List<Sprite>();
    private BuffDebuffSystem subscribedTo;
    private SpriteRenderer bodyRenderer;
    // Optional: the sprite the particles rise from (found automatically when empty)
    public SpriteRenderer BodyRenderer { set { bodyRenderer = value; } }
    private float nextBurst;

    public void Initialize(BuffDebuffSystem buffDebuff, Health target)
    {
        Unsubscribe();
        BuffDebuff = buffDebuff;
        Target = target;
        if (BuffDebuff != null)
        {
            subscribedTo = BuffDebuff;
            subscribedTo.OnEffectsChanged += HandleEffectsChanged;
        }
        Refresh();
    }

    private void OnDestroy() => Unsubscribe();

    private void Unsubscribe()
    {
        if (subscribedTo != null) subscribedTo.OnEffectsChanged -= HandleEffectsChanged;
        subscribedTo = null;
    }

    private void HandleEffectsChanged(Health changed)
    {
        if (changed == Target) Refresh();
    }

    private void Refresh()
    {
        if (OverlayRenderer != null) OverlayRenderer.enabled = false;
        if (BuffDebuff == null || Target == null) return;

        bool hadEffects = icons.Count > 0;
        icons.Clear();
        var active = BuffDebuff.GetActiveEffects(Target);
        for (int i = 0; i < active.Count; i++)
        {
            var icon = active[i].Data.Icon;
            if (icon != null && !icons.Contains(icon)) icons.Add(icon);
        }

        // A newly applied effect bursts right away, then settles into the normal interval
        if (icons.Count > 0 && !hadEffects) nextBurst = Time.time + 0.2f;
    }

    private void Update()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var p = live[i];
            p.Age += Time.deltaTime;
            if (p.Age >= p.Life)
            {
                p.Renderer.gameObject.SetActive(false);
                pool.Push(p);
                live.RemoveAt(i);
                continue;
            }

            float t = p.Age / p.Life;
            var pos = p.Start + Vector3.up * (RiseSpeed * p.Age);
            pos.x += Mathf.Sin(p.Age * 4f + p.SwayPhase) * Sway;
            p.Renderer.transform.position = pos;
            var c = p.Renderer.color;
            c.a = ParticleOpacity * (1f - t);
            p.Renderer.color = c;
        }

        if (icons.Count == 0 || Target == null || Target.IsDead || Time.time < nextBurst) return;
        nextBurst = Time.time + Random.Range(BurstInterval.x, BurstInterval.y);
        Burst();
    }

    private void Burst()
    {
        if (bodyRenderer == null)
        {
            foreach (var sr in Target.GetComponentsInChildren<SpriteRenderer>())
                if (sr != OverlayRenderer && sr.sprite != null) { bodyRenderer = sr; break; }
        }
        Bounds b = bodyRenderer != null ? bodyRenderer.bounds : new Bounds(Target.transform.position, Vector3.one);
        int order = bodyRenderer != null ? bodyRenderer.sortingOrder + 2 : 10;
        int layer = bodyRenderer != null ? bodyRenderer.sortingLayerID : 0;

        foreach (var icon in icons)
        {
            for (int n = 0; n < ParticlesPerEffect; n++)
            {
                var p = pool.Count > 0 ? pool.Pop() : NewParticle();
                var sr = p.Renderer;
                sr.sprite = icon;
                sr.sortingLayerID = layer;
                sr.sortingOrder = order;
                sr.transform.localScale = Vector3.one * ParticleSize * Random.Range(0.7f, 1.2f);
                sr.gameObject.SetActive(true);

                p.Age = 0f;
                p.Life = Lifetime * Random.Range(0.8f, 1.2f);
                p.SwayPhase = Random.value * 6.28f;
                // Start in the lower part of the sprite so they rise through and above it
                p.Start = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.center.y), b.center.z);
                sr.transform.position = p.Start;
                live.Add(p);
            }
        }
    }

    private Particle NewParticle()
    {
        var go = new GameObject("StatusParticle", typeof(SpriteRenderer));
        go.hideFlags = HideFlags.HideInHierarchy;
        go.transform.SetParent(transform, true);
        return new Particle { Renderer = go.GetComponent<SpriteRenderer>() };
    }
}
