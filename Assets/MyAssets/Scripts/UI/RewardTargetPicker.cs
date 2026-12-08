using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lets the player choose which party member receives a character-scoped reward.
// Plain class: it only owns a runtime-built canvas, so no scene setup is needed.
public class RewardTargetPicker
{
    private static UITheme Theme => UITheme.Instance;

    private GameObject root;
    private TMP_Text title;
    private RectTransform list;
    private Action<PartyMember> onPicked;
    private Action onCancel;
    private bool done;

    public void Open(RewardData reward, Action<PartyMember> picked, Action cancelled)
        => Open(reward.DisplayName, picked, cancelled);

    // canReceive lets callers grey out members who can't take the reward (e.g. item at max stack)
    public void Open(string rewardName, Action<PartyMember> picked, Action cancelled, Func<PartyMember, bool> canReceive = null, bool deadOnly = false)
    {
        if (root == null) Build();

        onPicked = picked;
        onCancel = cancelled;
        done = false;
        title.text = $"{rewardName}\n<size=60%>Who receives it?</size>";

        foreach (Transform child in list) UnityEngine.Object.Destroy(child.gameObject);

        foreach (var member in PartyManager.Instance.ActiveMembers)
        {
            if (member == null) continue;

            var captured = member;
            bool dead = member.Health.IsDead;
            bool blocked = !dead && (deadOnly || (canReceive != null && !canReceive(member)));
            string hp = dead ? (deadOnly ? "Fallen — revive" : "Fallen") : deadOnly ? "Alive" : blocked ? "Max stack" : $"{member.Health.CurrentHP} / {member.Health.MaxHP} HP";
            bool unusable = deadOnly ? !dead : (dead || blocked);
            var button = CreateCard(member.Data, hp, !deadOnly && dead || unusable);
            button.interactable = !unusable;
            button.onClick.AddListener(() => Pick(captured));
        }

        root.SetActive(true);
    }

    private Button CreateCard(Character character, string hp, bool dead)
    {
        var frameSprite = Theme.PickerCardFrameSprite != null ? Theme.PickerCardFrameSprite : Theme.CardSprite;
        var button = RuntimeUI.CreateButton(list, "", Theme.PickerCardSize, Theme.PickerCardColor, 34f, frameSprite, UISound.Select);

        var portraitSprite = character.RewardCardPortrait != null ? character.RewardCardPortrait : character.Portrait;
        var portraitRt = RuntimeUI.CreatePanel(button.transform, "Portrait", dead ? Theme.PickerFallenColor : Color.white);
        RuntimeUI.Stretch(portraitRt);
        portraitRt.SetAsFirstSibling();
        var portrait = portraitRt.GetComponent<Image>();
        portrait.sprite = portraitSprite;
        portrait.type = Image.Type.Simple;
        portrait.preserveAspect = Theme.PickerPortraitPreserveAspect;
        if (portraitSprite == null) portrait.color = dead ? Theme.PickerFallenColor : Theme.CardColor;
        button.targetGraphic = portrait;

        var strip = RuntimeUI.CreatePanel(button.transform, "LabelStrip", Theme.PickerLabelStripColor);
        strip.anchorMin = Vector2.zero;
        strip.anchorMax = new Vector2(1f, 0f);
        strip.pivot = new Vector2(0.5f, 0f);
        strip.offsetMin = Vector2.zero;
        strip.offsetMax = new Vector2(0f, Theme.PickerLabelStripHeight);
        strip.GetComponent<Image>().raycastTarget = false;

        var label = RuntimeUI.CreateText(strip, $"{character.CharacterName}\n<size=60%>{hp}</size>",
            Theme.PickerNameSize, TextAlignmentOptions.Center, Theme.PickerNameColor);
        RuntimeUI.Stretch(label.rectTransform);
        return button;
    }

    private void Pick(PartyMember member)
    {
        if (done) return;
        done = true;
        root.SetActive(false);
        onPicked?.Invoke(member);
    }

    private void Cancel()
    {
        if (done) return;
        done = true;
        root.SetActive(false);
        onCancel?.Invoke();
    }

    private void Build()
    {
        RuntimeUI.EnsureEventSystem();

        var canvas = RuntimeUI.CreateCanvas("RewardTargetCanvas", 60);
        root = canvas.gameObject;

        var dim = RuntimeUI.CreatePanel(canvas.transform, "Dim", Theme.PickerBackgroundColor, Theme.PickerBackgroundSprite);
        RuntimeUI.Stretch(dim);

        title = RuntimeUI.CreateText(dim, "", Theme.PickerTitleSize, TextAlignmentOptions.Center);
        RuntimeUI.Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1300f, 140f));

        list = RuntimeUI.CreatePanel(dim, "PartyList", Color.clear);
        RuntimeUI.Anchor(list, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700f, Theme.PickerCardSize.y + 40f));
        list.pivot = new Vector2(0.5f, 0.5f);
        var layout = list.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = Theme.PickerCardSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        var back = RuntimeUI.CreateButton(dim, "Back", new Vector2(320f, 80f), Theme.CancelButtonColor, 36f, null, UISound.Back);
        var rt = back.GetComponent<RectTransform>();
        RuntimeUI.Anchor(rt, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(320f, 80f));
        rt.pivot = new Vector2(0.5f, 0f);
        back.onClick.AddListener(Cancel);
    }
}
