using System.Collections;
using UnityEngine;
using TMPro;

public class GoldDisplayUI : MonoBehaviour
{
    public CurrencySystem Currency;
    public TMP_Text GoldText;

    private TMP_Text gainText;
    private Coroutine counting;
    private int displayed;
    private float pending;
    private float carry;
    private bool initialized;
    private Color baseColor;
    private Vector2 basePosition;

    private void Start()
    {
        baseColor = GoldText.color;
        basePosition = GoldText.rectTransform.anchoredPosition;
        Currency.OnGoldChanged += UpdateText;
        Currency.UpdateText();
    }

    private void UpdateText(int amount)
    {
        int gain = amount - displayed - Mathf.RoundToInt(pending);
        if (!initialized || gain <= 0 || !isActiveAndEnabled)
        {
            // First value, spending or a hidden display: just show the number
            initialized = true;
            ResetVisuals();
            displayed = amount;
            GoldText.text = amount.ToString();
            return;
        }

        pending += gain;
        if (counting == null) counting = StartCoroutine(CountUp());
    }

    // "+x" appears beside the total, then counts into it while the total turns green and shakes
    private IEnumerator CountUp()
    {
        var theme = UITheme.Instance;
        EnsureGainText();
        AudioManager.Instance?.PlayGoldGain();
        gainText.gameObject.SetActive(true);
        PlaceGainText();

        while (pending > 0f)
        {
            gainText.text = $"+{Mathf.CeilToInt(pending)}";
            yield return new WaitForSecondsRealtime(theme.GoldGainHold);

            GoldText.color = theme.GoldGainColor;
            while (pending > 0f)
            {
                float rate = Mathf.Max(pending / Mathf.Max(0.05f, theme.GoldCountTime), 30f);
                float step = Mathf.Min(pending, rate * Time.unscaledDeltaTime) + carry;
                int whole = Mathf.FloorToInt(step);
                carry = step - whole;
                pending -= whole;
                displayed += whole;

                GoldText.text = displayed.ToString();
                gainText.text = $"+{Mathf.CeilToInt(pending)}";
                PlaceGainText();
                GoldText.rectTransform.anchoredPosition = basePosition + Random.insideUnitCircle * theme.GoldShake;
                yield return null;
            }
            GoldText.color = baseColor;
            GoldText.rectTransform.anchoredPosition = basePosition;
        }

        displayed = Currency.Gold;
        GoldText.text = displayed.ToString();
        ResetVisuals();
    }

    private void ResetVisuals()
    {
        if (counting != null) StopCoroutine(counting);
        counting = null;
        pending = 0f;
        carry = 0f;
        if (gainText != null) gainText.gameObject.SetActive(false);
        GoldText.color = baseColor;
        GoldText.rectTransform.anchoredPosition = basePosition;
    }

    private void EnsureGainText()
    {
        if (gainText != null) return;

        var theme = UITheme.Instance;
        gainText = RuntimeUI.CreateText(GoldText.transform, "", GoldText.fontSize, TextAlignmentOptions.Left, theme.GoldGainColor);
        gainText.name = "GoldGain";
        if (GoldText.font != null) gainText.font = GoldText.font;
        gainText.enableWordWrapping = false;
        var rt = gainText.rectTransform;
        rt.anchorMin = rt.anchorMax = GoldText.rectTransform.pivot;
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(300f, GoldText.rectTransform.rect.height);
    }

    // Sits just right of the rendered number, whatever the text alignment
    private void PlaceGainText()
    {
        GoldText.ForceMeshUpdate();
        var b = GoldText.textBounds;
        gainText.rectTransform.anchoredPosition = new Vector2(b.max.x, b.center.y) + UITheme.Instance.GoldGainOffset;
    }

    private void OnDisable()
    {
        if (!initialized || GoldText == null) return;
        ResetVisuals();
        displayed = Currency != null ? Currency.Gold : displayed;
        GoldText.text = displayed.ToString();
    }

    private void OnDestroy()
    {
        if (Currency != null)
            Currency.OnGoldChanged -= UpdateText;
    }
}