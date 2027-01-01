using UnityEngine;

// Brief freeze when an attack connects. GameSpeedController applies it, so it restores the chosen combat speed afterwards.
public static class HitStop
{
    private static float until;

    public static bool Active => Time.unscaledTime < until;

    public static void Play(float seconds)
    {
        if (seconds <= 0f) return;
        until = Mathf.Max(until, Time.unscaledTime + seconds);
    }
}
