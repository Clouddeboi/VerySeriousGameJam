using System.Collections;
using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    public TextMeshPro Text;

    [Header("Punch")]
    public float PunchScale = 1.4f;
    public float PunchDuration = 0.15f;

    [Header("Float & Fade")]
    public float FloatDistance = 1f;
    public float LifeDuration = 1f;

    [Header("Pop style (damage numbers and effects)")]
    public float PopOvershoot = 1.6f;
    public float PopDuration = 0.12f;
    public float PopSettleDuration = 0.1f;
    public float DriftAngle = 35f;

    // Pop style: punchy scale, then drift in a random upward direction while fading
    [HideInInspector] public bool PopStyle;
    // Scales the whole pop (damage numbers grow with the hit)
    [HideInInspector] public float SizeMultiplier = 1f;

    [Header("Typewriter (optional)")]
    public float TypewriterCharDelay = 0.03f;

    private Vector3 startPos;

    public void Play(string content, Color color)
    {
        startPos = transform.position;
        Text.color = color;
        StartCoroutine(PlayRoutine(content));
    }

    private IEnumerator PlayRoutine(string content)
    {
        Text.text = "";
        transform.localScale = Vector3.zero;

        float t = 0f;
        if (PopStyle)
        {
            Text.text = content;

            while (t < PopDuration)
            {
                float p = 1f - Mathf.Pow(1f - t / PopDuration, 3f);
                transform.localScale = Vector3.one * (PopOvershoot * p * SizeMultiplier);
                t += Time.deltaTime;
                yield return null;
            }

            t = 0f;
            while (t < PopSettleDuration)
            {
                transform.localScale = Vector3.one * (Mathf.Lerp(PopOvershoot, 1f, t / PopSettleDuration) * SizeMultiplier);
                t += Time.deltaTime;
                yield return null;
            }
            transform.localScale = Vector3.one * SizeMultiplier;
        {
            while (t < PunchDuration)
            {
                float scale = Mathf.Lerp(0f, PunchScale, t / PunchDuration);
                transform.localScale = Vector3.one * scale;
                t += Time.deltaTime;
                yield return null;
            }
            transform.localScale = Vector3.one;

            if (TypewriterCharDelay > 0f)
            {
                for (int i = 0; i < content.Length; i++)
                {
                    Text.text = content.Substring(0, i + 1);
                    yield return new WaitForSeconds(TypewriterCharDelay);
                }
            }
            else
            {
                Text.text = content;
            }
        }

        Vector3 direction = PopStyle
            ? Quaternion.Euler(0f, 0f, Random.Range(-DriftAngle, DriftAngle)) * Vector3.up
            : Vector3.up;

        t = 0f;
        Color startColor = Text.color;
        while (t < LifeDuration)
        {
            float progress = t / LifeDuration;
            float travel = PopStyle ? 1f - (1f - progress) * (1f - progress) : progress;
            transform.position = startPos + direction * (FloatDistance * travel);

            Color c = startColor;
            c.a = Mathf.Lerp(1f, 0f, progress);
            Text.color = c;

            t += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }
}}