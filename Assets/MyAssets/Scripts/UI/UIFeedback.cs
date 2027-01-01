using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum UISound { None, Click, Back, Select, Locked, StartRun, PartyJoin, Replace, Error }

// Plays UI sounds from a persistent source so they survive scene loads (e.g. the start-run sound).
// Clips come from UITheme; volume follows the saved SFX/Master settings.
public static class UISfx
{
    private static AudioSource source;

    public static void Play(UISound sound) => Play(UITheme.Instance.GetClip(sound));

    public static void Play(AudioClip clip)
    {
        if (clip == null) return;

        if (source == null)
        {
            var go = new GameObject("UISfx");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        float volume = UITheme.Instance.SfxVolume
            * PlayerPrefs.GetFloat("SFXVolume", 1f) * PlayerPrefs.GetFloat("MasterVolume", 1f);
        source.PlayOneShot(clip, volume);
    }
}

// Hover enlarge + tint + sounds for code-built buttons. Tint uses the Button's colour block so it
// stacks on top of whatever base colour the button image has (e.g. selected card colours).
public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public UISound ClickSound = UISound.Click;
    public UISound LockedSound = UISound.Locked;

    [SerializeField] private Button button;
    private Vector3 baseScale;
    private Vector3 targetScale;
    [SerializeField] private float scaleSpeed = 14f;
    [SerializeField] private float hoverScale = 1.08f;

    public static void Attach(Button button, UISound clickSound, UISound lockedSound = UISound.Locked)
    {
        var theme = UITheme.Instance;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = theme.ButtonHoverTint;
        colors.selectedColor = Color.white;
        colors.pressedColor = theme.ButtonPressedTint;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.transition = Selectable.Transition.ColorTint;

        var fb = button.gameObject.AddComponent<UIButtonFeedback>();
        fb.button = button;
        fb.ClickSound = clickSound;
        fb.LockedSound = lockedSound;
        fb.hoverScale = theme.ButtonHoverScale;
        fb.scaleSpeed = theme.ButtonHoverScaleSpeed;
    }

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();
    }

    private void Start()
    {
        if (button == null) button = GetComponent<Button>();
        baseScale = transform.localScale;
        targetScale = baseScale;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * scaleSpeed);
    }

    private void OnDisable()
    {
        if (baseScale != Vector3.zero) transform.localScale = baseScale;
        targetScale = baseScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.IsInteractable()) return;
        targetScale = baseScale * hoverScale;
        UISfx.Play(UITheme.Instance.FindButtonSfx(name)?.Hover ?? UITheme.Instance.HoverSfx);
    }

    public void OnPointerExit(PointerEventData eventData) => targetScale = baseScale;

    public void OnPointerClick(PointerEventData eventData)
    {
        var own = UITheme.Instance.FindButtonSfx(name);
        if (own != null && own.Click != null && button.IsInteractable()) UISfx.Play(own.Click);
        else UISfx.Play(button.IsInteractable() ? ClickSound : LockedSound);
    }
}
