using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pops an item's icon on screen when it triggers. Called from ItemEffects.PlayTrigger.
// Combat items stack under the slot machine, room/reward items above the rewards panel,
// and major items slam down in the centre. Each lane shows its icons one by one, then fades them.
public static class ItemFeedback
{
    private enum Lane { Combat, Room, Major }

    private static Host host;
    private static Transform[] lanes;
    private static readonly Queue<UniqueItemSO>[] queues =
        { new Queue<UniqueItemSO>(), new Queue<UniqueItemSO>(), new Queue<UniqueItemSO>() };
    private static readonly bool[] running = new bool[3];

    private class Host : MonoBehaviour { }

    public static void Show(UniqueItemSO item, bool major = false)
    {
        if (item == null || item.Icon == null || !Application.isPlaying) return;
        EnsureHost();

        // The item's IsMajor flag alone decides whether it slams in the centre
        Lane lane = item.IsMajor ? Lane.Major
            : GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Combat ? Lane.Combat
            : Lane.Room;

        int li = (int)lane;
        // One icon per item per batch, even when an item has several effects or several holders
        if (queues[li].Contains(item) || shown[li].Contains(item)) return;
        queues[li].Enqueue(item);
        if (!running[li]) host.StartCoroutine(RunLane(lane));
    }

    private static readonly HashSet<UniqueItemSO>[] shown =
        { new HashSet<UniqueItemSO>(), new HashSet<UniqueItemSO>(), new HashSet<UniqueItemSO>() };

    private static void EnsureHost()
    {
        if (host != null) return;

        var go = new GameObject("ItemFeedback");
        Object.DontDestroyOnLoad(go);
        host = go.AddComponent<Host>();

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var theme = UITheme.Instance;
        lanes = new[]
        {
            CreateLane(go.transform, "Combat", theme.ItemPopCombatAnchor, true),
            CreateLane(go.transform, "Room", theme.ItemPopRoomAnchor, true),
            CreateLane(go.transform, "Major", theme.ItemPopMajorAnchor, true),
        };
    }

    private static Transform CreateLane(Transform parent, string name, Vector2 anchor, bool row)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(1200f, 300f);
        if (row)
        {
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 16f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        }
        return rt;
    }

    private static IEnumerator RunLane(Lane lane)
    {
        int i = (int)lane;
        running[i] = true;
        var theme = UITheme.Instance;

        bool major = lane == Lane.Major;

        // Icons appear one by one; nothing fades until the whole batch has been shown
        var icons = new List<(RectTransform rt, CanvasGroup group)>();
        while (queues[i].Count > 0)
        {
            while (queues[i].Count > 0)
            {
                yield return new WaitForSecondsRealtime(theme.ItemPopDelay);
                var item = queues[i].Dequeue();
                shown[i].Add(item);
                var rt = MakeIcon(item, lanes[i], major ? theme.ItemSlamSize : theme.ItemPopSize, out var group);
                icons.Add((rt, group));
                if (major)
                {
                    AddNameLabel(rt, item, theme);
                    host.StartCoroutine(Slam(rt, group));
                    yield return new WaitForSecondsRealtime(theme.ItemSlamStagger);
                }
                else
                {
                    AudioManager.Instance?.PlayItemPop();
                    host.StartCoroutine(PopIn(rt, theme.ItemPopTime));
                    yield return new WaitForSecondsRealtime(theme.ItemPopStagger);
                }
            }
            yield return new WaitForSecondsRealtime(major ? theme.ItemSlamHold : theme.ItemPopHold);
        }

        for (float t = 0f; t < theme.ItemPopFade; t += Time.unscaledDeltaTime)
        {
            foreach (var icon in icons) if (icon.group != null) icon.group.alpha = 1f - t / theme.ItemPopFade;
            yield return null;
        }
        foreach (var icon in icons) if (icon.rt != null) Object.Destroy(icon.rt.gameObject);
        shown[i].Clear();
        running[i] = false;
        if (queues[i].Count > 0) { running[i] = true; host.StartCoroutine(RunLane(lane)); }
    }

    private static RectTransform MakeIcon(UniqueItemSO item, Transform lane, float size, out CanvasGroup group)
    {
        var go = new GameObject(item.name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(lane, false);
        rt.sizeDelta = new Vector2(size, size);
        var image = go.AddComponent<Image>();
        image.sprite = item.Icon;
        image.preserveAspect = true;
        image.raycastTarget = false;
        group = go.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        return rt;
    }

    private static IEnumerator PopIn(RectTransform rt, float time)
    {
        for (float t = 0f; t < time && rt != null; t += Time.unscaledDeltaTime)
        {
            float p = t / time;
            rt.localScale = Vector3.one * (p < 0.7f ? Mathf.Lerp(0f, 1.25f, p / 0.7f) : Mathf.Lerp(1.25f, 1f, (p - 0.7f) / 0.3f));
            yield return null;
        }
        if (rt != null) rt.localScale = Vector3.one;
    }

    private static void AddNameLabel(RectTransform rt, UniqueItemSO item, UITheme theme)
    {
        if (!string.IsNullOrEmpty(item.ItemName))
        {
            var lgo = new GameObject("Name", typeof(RectTransform));
            lgo.transform.SetParent(rt, false);
            TMP_Text label = lgo.AddComponent<TextMeshProUGUI>();
            if (theme.Font != null) label.font = theme.Font;
            label.text = item.ItemName;
            label.fontSize = 48f;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            label.color = theme.GetRarityColor(item.Rarity);
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0.5f, 0f);
            lrt.anchorMax = new Vector2(0.5f, 0f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = new Vector2(0f, -10f);
            lrt.sizeDelta = new Vector2(900f, 70f);
        }
    }

    private static IEnumerator Slam(RectTransform rt, CanvasGroup group)
    {
        var theme = UITheme.Instance;

        // Starts huge and transparent, then drops hard onto the slot machine
        float slam = Mathf.Max(0.05f, theme.ItemSlamTime);
        for (float t = 0f; t < slam; t += Time.unscaledDeltaTime)
        {
            float p = t / slam;
            rt.localScale = Vector3.one * Mathf.Lerp(theme.ItemSlamStartScale, 1f, p * p);
            group.alpha = Mathf.Clamp01(p * 2f);
            yield return null;
        }
        rt.localScale = Vector3.one;
        group.alpha = 1f;

        AudioManager.Instance?.PlayItemSlam();
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(theme.ItemSlamShakeTime, theme.ItemSlamShakeMagnitude);

        // Pop overshoot plus a shake on the icon itself
        const float settle = 0.35f;
        Vector3 home = rt.localPosition;
        for (float t = 0f; t < settle && rt != null; t += Time.unscaledDeltaTime)
        {
            float p = t / settle;
            rt.localScale = Vector3.one * (1f + 0.3f * (1f - p) * (1f - p));
            rt.localPosition = home + (Vector3)(Random.insideUnitCircle * 18f * (1f - p));
            yield return null;
        }
        if (rt != null) { rt.localScale = Vector3.one; rt.localPosition = home; }
    }
}
