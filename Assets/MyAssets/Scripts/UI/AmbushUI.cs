using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Coin flip shown when entering a room: call it right and nothing happens, call it wrong and you're ambushed.
// The coin stays centred, the question sits at the top and the buttons at the bottom, so the coin is always visible.
public class AmbushUI : OptionRoomUI
{
    [Header("Ambush references")]
    public Image Coin;
    public RectTransform ButtonRow;
    public CardView ButtonPrefab;

    public void Open(System.Action<bool> onResult)
    {
        AudioManager.Instance.PlayAmbushMusic();
        Show(Theme.AmbushTitle, Theme.AmbushSubtitle, null);
        Coin.sprite = Theme.CoinHeadsSprite;
        Coin.transform.localScale = Vector3.one;
        SetButtons((Theme.HeadsLabel, () => StartCoroutine(Flip(true, onResult))),
                   (Theme.TailsLabel, () => StartCoroutine(Flip(false, onResult))));
    }

    private void SetButtons(params (string label, UnityEngine.Events.UnityAction action)[] buttons)
    {
        foreach (Transform child in ButtonRow) Destroy(child.gameObject);
        foreach (var (label, action) in buttons)
        {
            var card = Instantiate(ButtonPrefab, ButtonRow);
            card.Label.text = label;
            card.Button.onClick.AddListener(action);
        }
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
            Coin.sprite = face ? Theme.CoinHeadsSprite : Theme.CoinTailsSprite;
            yield return new WaitForSeconds(Theme.CoinFrameInterval);
        }

        Coin.sprite = heads ? Theme.CoinHeadsSprite : Theme.CoinTailsSprite;
        AudioManager.Instance.StopSlotReelSpin();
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
            Coin.transform.localScale = Vector3.one * Mathf.Lerp(1f, Theme.CoinPopScale, k);
            yield return null;
        }
        Coin.transform.localScale = Vector3.one;
    }
}
