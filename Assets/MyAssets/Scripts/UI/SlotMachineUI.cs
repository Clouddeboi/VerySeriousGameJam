using System.Collections.Generic;
using UnityEngine;

public class SlotMachineUI : MonoBehaviour
{
    public SlotMachineSystem SlotMachine;
    public CameraShake CameraShake;

    public SlotReelVisual WeaponReelVisual;
    public SlotReelVisual ElementReelVisual;
    public SlotReelVisual ModifierReelVisual;

    [Tooltip("Row above the slot machine that shows the attack as icons (Weather Orb / Weighted Dice re-rolls are added here)")]
    public AttackIconRow IconRow;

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

    [Header("Camera Shake On Jackpot")]
    public float JackpotShakeDuration = 0.3f;
    public float JackpotShakeMagnitude = 0.15f;
    [Tooltip("Added to the magnitude for every jackpot after the first")]
    public float JackpotShakePerExtra = 0.1f;

    public void PlaySpinAnimation(SlotResult result, bool skipWeaponSpin,
        System.Action onComplete)
    {
        RefreshLockIcons();
        AudioManager.Instance.PlaySlotSpinStart(); 
        Sprite weaponSprite = result.Weapon ? result.Weapon.Icon : null;
        Sprite elementSprite = result.Element ? result.Element.Icon : null;
        Sprite modifierSprite = result.Modifier ? result.Modifier.Icon : null;

        // Weapon, element and modifier first, then each extra roll re-spins the same element or modifier reel
        var steps = new List<(SlotReelVisual reel, Sprite sprite, int group)>
        {
            (ElementReelVisual, elementSprite, AttackIconRow.ElementGroup),
            (ModifierReelVisual, modifierSprite, AttackIconRow.ModifierGroup)
        };
        if (result.ExtraElements != null)
            foreach (var e in result.ExtraElements)
                steps.Add((ElementReelVisual, e ? e.Icon : null, AttackIconRow.ElementGroup));
        if (result.ExtraModifiers != null)
            foreach (var m in result.ExtraModifiers)
                steps.Add((ModifierReelVisual, m ? m.Icon : null, AttackIconRow.ModifierGroup));

        if (IconRow != null) IconRow.Clear();

        System.Action runSteps = () => RunSteps(steps, 0, onComplete);
        if (skipWeaponSpin)
        {
            WeaponReelVisual.SetIdle(weaponSprite);
            AddToRow(weaponSprite, AttackIconRow.WeaponGroup, WeaponReelVisual);
            runSteps();
        }
        else
        {
            WeaponReelVisual.PlaySpin(weaponSprite, () =>
            {
                AddToRow(weaponSprite, AttackIconRow.WeaponGroup, WeaponReelVisual);
                runSteps();
            }, false, OnReelLanded);
        }
    }

    private void RunSteps(List<(SlotReelVisual reel, Sprite sprite, int group)> steps, int index, System.Action onComplete)
    {
        if (index >= steps.Count) { onComplete?.Invoke(); return; }

        var step = steps[index];
        bool last = index == steps.Count - 1;
        step.reel.PlaySpin(step.sprite, () =>
        {
            // The attack only starts once the final icon has landed in the row
            AddToRow(step.sprite, step.group, step.reel, last ? onComplete : null);
            if (!last) StartCoroutine(NextStep(steps, index + 1, onComplete));
        }, false, OnReelLanded);
    }

    private System.Collections.IEnumerator NextStep(List<(SlotReelVisual reel, Sprite sprite, int group)> steps, int index, System.Action onComplete)
    {
        var theme = UITheme.Instance;
        if (index < steps.Count && theme.AttackIconStagger > 0f)
            yield return new WaitForSeconds(theme.AttackIconStagger);
        RunSteps(steps, index, onComplete);
    }

    private void OnReelLanded()
    {
        AudioManager.Instance.PlaySlotReelStop();
        if (CameraShake != null) CameraShake.Shake(CameraShakeDuration, CameraShakeMagnitude);
    }

    // count = jackpots in this attack (reel jackpot + each matched synergy); shake grows with each extra one
    public void ShowJackpotText(int count = 1)
    {
        if (IconRow != null) IconRow.ShowJackpot(count);
        if (CameraShake != null)
            CameraShake.Shake(JackpotShakeDuration, JackpotShakeMagnitude + (count - 1) * JackpotShakePerExtra);
    }

    private void AddToRow(Sprite sprite, int group, SlotReelVisual reel, System.Action onDone = null)
    {
        if (IconRow != null) IconRow.Add(sprite, group, reel.IconImage.transform.position, onDone);
        else onDone?.Invoke();
    }

    public void ResetReelsToIdle()
    {
        if (SlotMachine.IsWeaponLocked && SlotMachine.LockedWeapon?.Icon != null)
            WeaponReelVisual.SetIdle(SlotMachine.LockedWeapon.Icon);
        else
            WeaponReelVisual.SetIdle(WeaponIdleSprite);

        ElementReelVisual.SetIdle(ElementIdleSprite);
        ModifierReelVisual.SetIdle(ModifierIdleSprite);

        if (IconRow != null) IconRow.Clear();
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