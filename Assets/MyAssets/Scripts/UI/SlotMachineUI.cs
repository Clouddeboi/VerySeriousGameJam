using System.Collections.Generic;
using UnityEngine;

public class SlotMachineUI : MonoBehaviour
{
    public SlotMachineSystem SlotMachine;
    public CameraShake CameraShake;

    public SlotReelVisual WeaponReelVisual;
    public SlotReelVisual ElementReelVisual;
    public SlotReelVisual ModifierReelVisual;

    [Header("Extra Reels (Weather Orb / Weighted Dice)")]
    [Tooltip("Prefab with a SlotReelVisual, spawned as a child of each anchor")]
    public SlotReelVisual ExtraReelPrefab;
    [Tooltip("Slot 0 = used for 1 copy (and 2 copies), slot 1 = second copy")]
    public Transform[] ExtraElementAnchors;
    public Transform[] ExtraModifierAnchors;

    public GameObject WeaponLockIcon;
    public GameObject ElementLockIcon;
    public GameObject ModifierLockIcon;

    [Header("Idle State")]
    public Sprite WeaponIdleSprite;
    public Sprite ElementIdleSprite;
    public Sprite ModifierIdleSprite;

    public FloatingTextSpawner TextSpawner;
    public Transform SlotResultTextSpawnPoint;

    [Header("Camera Shake On Landing")]
    public float CameraShakeDuration = 0.15f;
    public float CameraShakeMagnitude = 0.1f;

    public void PlaySpinAnimation(SlotResult result, bool skipWeaponSpin,
        System.Action onComplete)
    {
        RefreshLockIcons();

        Sprite weaponSprite = result.Weapon ? result.Weapon.Icon : null;
        Sprite elementSprite = result.Element ? result.Element.Icon : null;
        Sprite modifierSprite = result.Modifier ? result.Modifier.Icon : null;

        int extraElements = result.ExtraElements != null ? result.ExtraElements.Length : 0;
        int extraModifiers = result.ExtraModifiers != null ? result.ExtraModifiers.Length : 0;
        SyncExtras(ExtraElementAnchors, extraElementVisuals, extraElements);
        SyncExtras(ExtraModifierAnchors, extraModifierVisuals, extraModifiers);

        var extraElementSprites = new Sprite[extraElements];
        for (int i = 0; i < extraElements; i++)
            extraElementSprites[i] = result.ExtraElements[i] ? result.ExtraElements[i].Icon : null;
        var extraModifierSprites = new Sprite[extraModifiers];
        for (int i = 0; i < extraModifiers; i++)
            extraModifierSprites[i] = result.ExtraModifiers[i] ? result.ExtraModifiers[i].Icon : null;

        System.Action spinElement = null;
        System.Action spinModifier = null;
        spinElement = () => SpinReel(ElementReelVisual, extraElementVisuals, elementSprite, extraElementSprites, () =>
        {
            CameraShake.Shake(CameraShakeDuration, CameraShakeMagnitude);
            spinModifier();
        });
        spinModifier = () => SpinReel(ModifierReelVisual, extraModifierVisuals, modifierSprite, extraModifierSprites, () =>
        {
            CameraShake.Shake(CameraShakeDuration, CameraShakeMagnitude);
            onComplete?.Invoke();
        });

        if (skipWeaponSpin)
        {
            WeaponReelVisual.SetIdle(weaponSprite);
            spinElement();
        }
        else
        {
            WeaponReelVisual.PlaySpin(weaponSprite, () =>
            {
                CameraShake.Shake(CameraShakeDuration, CameraShakeMagnitude);
                spinElement();
            });
        }
    }

    // Extra reels spin silently alongside their main reel; the main reel drives the sequence
    private static void SpinReel(SlotReelVisual main, List<SlotReelVisual> extras, Sprite sprite, Sprite[] extraSprites, System.Action done)
    {
        for (int i = 0; i < extras.Count; i++)
            if (extras[i].gameObject.activeSelf)
                extras[i].PlaySpin(i < extraSprites.Length ? extraSprites[i] : null, null, true);
        main.PlaySpin(sprite, done);
    }

    private readonly List<SlotReelVisual> extraElementVisuals = new List<SlotReelVisual>();
    private readonly List<SlotReelVisual> extraModifierVisuals = new List<SlotReelVisual>();

    // Copies of the reel: one extra sits above it, two sit above and below
    private void SyncExtras(Transform[] anchors, List<SlotReelVisual> clones, int count)
    {
        count = Mathf.Min(count, anchors != null ? anchors.Length : 0);
        while (clones.Count < count)
        {
            var clone = Instantiate(ExtraReelPrefab, anchors[clones.Count]);
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;
            clones.Add(clone);
        }

        for (int i = 0; i < clones.Count; i++)
            clones[i].gameObject.SetActive(i < count);
    }

    public void ResetReelsToIdle()
    {
        if (SlotMachine.IsWeaponLocked && SlotMachine.LockedWeapon?.Icon != null)
            WeaponReelVisual.SetIdle(SlotMachine.LockedWeapon.Icon);
        else
            WeaponReelVisual.SetIdle(WeaponIdleSprite);

        ElementReelVisual.SetIdle(ElementIdleSprite);
        ModifierReelVisual.SetIdle(ModifierIdleSprite);

        SyncExtras(ExtraElementAnchors, extraElementVisuals, SlotMachine.ExtraElementCount);
        SyncExtras(ExtraModifierAnchors, extraModifierVisuals, SlotMachine.ExtraModifierCount);
        foreach (var v in extraElementVisuals) if (v.gameObject.activeSelf) v.SetIdle(ElementIdleSprite);
        foreach (var v in extraModifierVisuals) if (v.gameObject.activeSelf) v.SetIdle(ModifierIdleSprite);
    }

    public void RefreshLockIcons()
    {
        WeaponLockIcon.SetActive(SlotMachine.WeaponLocked);
        ElementLockIcon.SetActive(SlotMachine.ElementLocked);
        ModifierLockIcon.SetActive(SlotMachine.ModifierLocked);
    }

    public void OnWeaponLockClicked() { SlotMachine.ToggleLock("Weapon"); RefreshLockIcons(); }
    public void OnElementLockClicked() { SlotMachine.ToggleLock("Element"); RefreshLockIcons(); }
    public void OnModifierLockClicked() { SlotMachine.ToggleLock("Modifier"); RefreshLockIcons(); }
}