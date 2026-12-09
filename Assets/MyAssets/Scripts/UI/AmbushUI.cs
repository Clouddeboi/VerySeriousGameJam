using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Coin flip shown when entering a room: call it right and nothing happens, call it wrong and you're ambushed.
// The coin swaps faces like the slot reels, then lands on the real result.
public class AmbushUI : OptionRoomUI
{
    public void Open(System.Action<bool> onResult)
    {
        AudioManager.Instance.PlayAmbushMusic();
        Show(Theme.AmbushTitle, Theme.AmbushSubtitle, null);
        AddOption(Theme.HeadsLabel).onClick.AddListener(() => StartCoroutine(Flip(true, onResult)));
        AddOption(Theme.TailsLabel).onClick.AddListener(() => StartCoroutine(Flip(false, onResult)));
    }

    private IEnumerator Flip(bool calledHeads, System.Action<bool> onResult)
    {
        Show(Theme.AmbushFlippingTitle, "", null);
        Image coin = AddImage(Theme.CoinSize);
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
        yield return new WaitForSeconds(Theme.CoinResultPause);

        bool won = heads == calledHeads;
        Show(won ? Theme.AmbushWinTitle : Theme.AmbushLoseTitle,
             won ? Theme.AmbushWinSubtitle : Theme.AmbushLoseSubtitle,
             () => onResult?.Invoke(won));
        AddImage(Theme.CoinSize).sprite = heads ? Theme.CoinHeadsSprite : Theme.CoinTailsSprite;
        AddOption(Theme.AmbushContinueLabel).onClick.AddListener(Close);
    }
}
