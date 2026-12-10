using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Coin flip shown when entering a room: call it right and nothing happens, call it wrong and you're ambushed.
// The coin stays centred, the question sits at the top and the buttons at the bottom, so the coin is always visible.
public class AmbushUI : OptionRoomUI
{
    private Image coin;
    private RectTransform buttonRow;

    public void Open(System.Action<bool> onResult)
    {
        AudioManager.Instance.PlayAmbushMusic();
        Show(Theme.AmbushTitle, Theme.AmbushSubtitle, null);
        EnsureLayout();
        coin.sprite = Theme.CoinHeadsSprite;
        coin.transform.localScale = Vector3.one;
        SetButtons((Theme.HeadsLabel, () => StartCoroutine(Flip(true, onResult))),
                   (Theme.TailsLabel, () => StartCoroutine(Flip(false, onResult))));
    }

    private void EnsureLayout()
    {
        if (coin != null) return;

        var coinRt = RuntimeUI.CreatePanel(Panel, "Coin", Color.white);
        RuntimeUI.Anchor(coinRt, new Vector2(0.5f, 0.5f), Theme.CoinOffset, Theme.CoinSize);
        coin = coinRt.GetComponent<Image>();
        coin.preserveAspect = true;
        coin.raycastTarget = false;

        buttonRow = RuntimeUI.CreatePanel(Panel, "Buttons", Color.clear);
        RuntimeUI.Anchor(buttonRow, new Vector2(0.5f, 0f), new Vector2(0f, Theme.AmbushButtonsBottomOffset), Vector2.zero);
        var layout = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = Theme.AmbushButtonSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        var fitter = buttonRow.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private void SetButtons(params (string label, UnityEngine.Events.UnityAction action)[] buttons)
    {
        foreach (Transform child in buttonRow) Destroy(child.gameObject);
        foreach (var (label, action) in buttons)
            RuntimeUI.CreateButton(buttonRow, label, Theme.AmbushButtonSize, Theme.AmbushButtonColor,
                Theme.AmbushButtonFontSize, null, UISound.Select).onClick.AddListener(action);
    }

    private IEnumerator Flip(bool calledHeads, System.Action<bool> onResult)
    {
        Show(Theme.AmbushFlippingTitle, "", null);
        SetButtons();
        AudioManager.Instance.PlaySlotReelSpin();

        bool heads = Random.value < 0.5f;
        bool face = true;
        for (float t = 0f; t < Theme.CoinSpinDuration; t += Theme.CoinFrameInterval)
        {
            face = !face;
            coin.sprite = face ? Theme.CoinHeadsSprite : Theme.CoinTailsSprite;
            yield return new WaitForSeconds(Theme.CoinFrameInterval);
        }

        coin.sprite = heads ? Theme.CoinHeadsSprite : Theme.CoinTailsSprite;
        yield return Pop();
        yield return new WaitForSeconds(Theme.CoinResultPause);

        bool won = heads == calledHeads;
        Show(won ? Theme.AmbushWinTitle : Theme.AmbushLoseTitle,
             won ? Theme.AmbushWinSubtitle : Theme.AmbushLoseSubtitle,
             () => onResult?.Invoke(won));
        SetButtons((Theme.AmbushContinueLabel, Close));
    }

    // Scales the coin up and back down when it lands, like the reel landing impact
    private IEnumerator Pop()
    {
        float half = Mathf.Max(0.01f, Theme.CoinPopDuration);
        for (float t = 0f; t < half * 2f; t += Time.deltaTime)
        {
            float k = t < half ? t / half : 2f - t / half;
            coin.transform.localScale = Vector3.one * Mathf.Lerp(1f, Theme.CoinPopScale, k);
            yield return null;
        }
        coin.transform.localScale = Vector3.one;
    }
}
