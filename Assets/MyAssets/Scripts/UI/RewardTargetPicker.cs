using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lets the player choose which party member receives a character-scoped reward.
// The layout is real scene objects in the Game scene (Tools > UI > Reward Target Picker > Build);
// this only fills the party cards and reports the choice.
public class RewardTargetPicker : MonoBehaviour
{
    private static RewardTargetPicker cached;

    public static RewardTargetPicker Instance
    {
        get
        {
            if (cached == null) cached = FindFirstObjectByType<RewardTargetPicker>(FindObjectsInactive.Include);
            if (cached == null) Debug.LogError("[RewardTargetPicker] UI not built. Run Tools > UI > Reward Target Picker > Build in the Game scene.");
            return cached;
        }
    }

    [Header("Scene references")]
    [Tooltip("Canvas object, hidden until a pick is needed")]
    public GameObject Panel;
    public TMP_Text Title;
    public RectTransform List;
    public PickerCardView CardPrefab;
    public Button BackButton;

    [Header("Colours")]
    public Color FallenColor = new Color(0.3f, 0.3f, 0.3f, 1f);
    public Color EmptyPortraitColor = Color.white;

    private Action<PartyMember> onPicked;
    private Action onCancel;
    private bool done;

    private void Awake()
    {
        cached = this;
        if (Panel != null) Panel.SetActive(false);
        if (BackButton != null) BackButton.onClick.AddListener(Cancel);
    }

    public void Open(RewardData reward, Action<PartyMember> picked, Action cancelled)
        => Open(reward.DisplayName, picked, cancelled);

    // canReceive lets callers grey out members who can't take the reward (e.g. item at max stack)
    public void Open(string rewardName, Action<PartyMember> picked, Action cancelled, Func<PartyMember, bool> canReceive = null, bool deadOnly = false)
    {
        onPicked = picked;
        onCancel = cancelled;
        done = false;
        Title.text = $"{rewardName}\n<size=60%>Who receives it?</size>";

        foreach (Transform child in List) Destroy(child.gameObject);

        foreach (var member in PartyManager.Instance.ActiveMembers)
        {
            if (member == null) continue;

            var captured = member;
            bool dead = member.Health.IsDead;
            bool blocked = !dead && (deadOnly || (canReceive != null && !canReceive(member)));
            string hp = dead ? (deadOnly ? "Fallen — revive" : "Fallen") : deadOnly ? "Alive" : blocked ? "Max stack" : $"{member.Health.CurrentHP} / {member.Health.MaxHP} HP";
            bool unusable = deadOnly ? !dead : (dead || blocked);

            var card = Instantiate(CardPrefab, List);
            bool tint = (!deadOnly && dead) || unusable;
            var character = member.Data;
            var sprite = character.RewardCardPortrait != null ? character.RewardCardPortrait : character.Portrait;
            card.Portrait.sprite = sprite;
            card.Portrait.color = tint ? FallenColor : (sprite == null ? EmptyPortraitColor : Color.white);
            card.Label.text = $"{character.CharacterName}\n<size=60%>{hp}</size>";
            card.Button.interactable = !unusable;
            card.Button.onClick.AddListener(() => Pick(captured));
        }

        Panel.SetActive(true);
    }

    private void Pick(PartyMember member)
    {
        if (done) return;
        done = true;
        Panel.SetActive(false);
        onPicked?.Invoke(member);
    }

    private void Cancel()
    {
        if (done) return;
        done = true;
        Panel.SetActive(false);
        onCancel?.Invoke();
    }
}
