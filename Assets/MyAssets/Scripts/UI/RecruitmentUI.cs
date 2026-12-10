using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Recruitment room: offers one character, then adds them (or replaces a member when the party is full).
// The UI is built in code the first time it's needed, so no scene setup is required.
public class RecruitmentUI : MonoBehaviour
{
    private static UITheme Theme => UITheme.Instance;

    private GameObject panelRoot;
    private GameObject offerView;
    private GameObject replaceView;
    private Image portrait;
    private TMP_Text titleText;
    private TMP_Text infoText;
    private TMP_Text messageText;
    private RectTransform replaceList;
    private Button confirmButton;
    private Button recruitButton;
    private Button leaveButton;

    private readonly Dictionary<PartyMember, Image> replaceCards = new Dictionary<PartyMember, Image>();
    private Character candidate;
    private PartyMember replaceTarget;
    private System.Action onClosed;
    private bool busy;

    private CurrencySystem currency;
    private int price;

    public void Open(CurrencySystem currencySystem, System.Action onDone)
    {
        currency = currencySystem;
        var roster = CharacterRoster.Instance;
        candidate = PickCandidate(roster);
        if (candidate == null)
        {
            Debug.Log("[Recruitment] Nobody available to recruit — skipping room.");
            onDone?.Invoke();
            return;
        }

        if (panelRoot == null) Build();

        onClosed = onDone;
        busy = false;
        replaceTarget = null;
        messageText.text = "";

        portrait.sprite = candidate.Portrait;
        portrait.enabled = candidate.Portrait != null;
        price = RunState.RecruitPrice(candidate);
        infoText.text = RuntimeUI.DescribeCharacter(candidate);
        titleText.text = $"A traveller offers to join you for {price} gold";
        recruitButton.GetComponentInChildren<TMP_Text>().text = $"Recruit ({price}g)";

        recruitButton.interactable = true;
        leaveButton.interactable = true;
        offerView.SetActive(true);
        replaceView.SetActive(false);
        panelRoot.SetActive(true);
    }

    // Prefers characters the player hasn't unlocked yet, and never offers someone already in the party
    private static Character PickCandidate(CharacterRoster roster)
    {
        if (roster == null || roster.Characters == null) return null;

        var locked = new List<Character>();
        var unlocked = new List<Character>();
        foreach (var c in roster.Characters)
        {
            if (c == null || PartyManager.Instance.Contains(c) || RunState.Current.Retired.Contains(c)) continue;
            (CharacterUnlocks.IsUnlocked(c) ? unlocked : locked).Add(c);
        }

        var pool = locked.Count > 0 ? locked : unlocked;
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
    }

    private void Build()
    {
        RuntimeUI.EnsureEventSystem();

        var canvas = RuntimeUI.CreateCanvas("RecruitmentCanvas", 50);
        canvas.transform.SetParent(transform, false);
        panelRoot = canvas.gameObject;

        var dim = RuntimeUI.CreatePanel(canvas.transform, "Dim", Theme.DimmerColor);
        RuntimeUI.Stretch(dim);

        var panel = RuntimeUI.CreatePanel(dim, "Panel", Theme.PanelSprite != null ? Color.white : Theme.PanelColor, Theme.PanelSprite);
        RuntimeUI.Stretch(panel);

        titleText = RuntimeUI.CreateText(panel, "", 50f, TextAlignmentOptions.Center);
        RuntimeUI.Anchor(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1300f, 80f));

        messageText = RuntimeUI.CreateText(panel, "", 28f, TextAlignmentOptions.Center, Theme.WarningTextColor);
        RuntimeUI.Anchor(messageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1300f, 40f));

        BuildOfferView(panel);
        BuildReplaceView(panel);
    }

    private void BuildOfferView(RectTransform panel)
    {
        var view = RuntimeUI.CreatePanel(panel, "OfferView", Color.clear);
        RuntimeUI.Stretch(view);
        offerView = view.gameObject;

        var portraitRt = RuntimeUI.CreatePanel(view, "Portrait", Theme.PortraitFrameColor, Theme.PortraitFrameSprite);
        RuntimeUI.Anchor(portraitRt, new Vector2(0f, 1f), new Vector2(60f, -130f), new Vector2(380f, 380f));
        portrait = portraitRt.GetComponent<Image>();
        portrait.preserveAspect = true;

        infoText = RuntimeUI.CreateText(view, "", 30f, TextAlignmentOptions.TopLeft);
        RuntimeUI.Anchor(infoText.rectTransform, new Vector2(1f, 1f), new Vector2(-60f, -130f), new Vector2(800f, 520f));
        infoText.enableWordWrapping = true;

        recruitButton = RuntimeUI.CreateButton(view, "Recruit", new Vector2(320f, 80f), Theme.ConfirmButtonColor, 38f, null, UISound.None);
        RuntimeUI.Anchor(recruitButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-200f, 30f), new Vector2(320f, 80f));
        recruitButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        recruitButton.onClick.AddListener(HandleRecruitClicked);

        leaveButton = RuntimeUI.CreateButton(view, "Leave", new Vector2(320f, 80f), Theme.CancelButtonColor, 38f, null, UISound.Back);
        RuntimeUI.Anchor(leaveButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(200f, 30f), new Vector2(320f, 80f));
        leaveButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        leaveButton.onClick.AddListener(HandleLeaveClicked);
    }

    private void BuildReplaceView(RectTransform panel)
    {
        var view = RuntimeUI.CreatePanel(panel, "ReplaceView", Color.clear);
        RuntimeUI.Stretch(view);
        replaceView = view.gameObject;

        var prompt = RuntimeUI.CreateText(view, "", 34f, TextAlignmentOptions.Center);
        prompt.name = "Prompt";
        RuntimeUI.Anchor(prompt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1300f, 60f));
        prompt.text = "Your party is full. Choose who to replace:";

        replaceList = RuntimeUI.CreatePanel(view, "PartyList", Color.clear);
        RuntimeUI.Anchor(replaceList, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1300f, 360f));
        replaceList.pivot = new Vector2(0.5f, 0.5f);
        var layout = replaceList.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 20f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        confirmButton = RuntimeUI.CreateButton(view, "Confirm Replace", new Vector2(420f, 80f), Theme.ConfirmButtonColor, 36f, null, UISound.None);
        RuntimeUI.Anchor(confirmButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-240f, 30f), new Vector2(420f, 80f));
        confirmButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        confirmButton.onClick.AddListener(HandleConfirmReplace);

        var back = RuntimeUI.CreateButton(view, "Back", new Vector2(320f, 80f), Theme.CancelButtonColor, 36f, null, UISound.Back);
        RuntimeUI.Anchor(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(240f, 30f), new Vector2(320f, 80f));
        back.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        back.onClick.AddListener(() =>
        {
            if (busy) return;
            replaceView.SetActive(false);
            offerView.SetActive(true);
            messageText.text = "";
        });
    }

    private void HandleRecruitClicked()
    {
        if (busy) return;

        if (currency == null || currency.Gold < price)
        {
            UISfx.Play(UISound.Error);
            messageText.text = $"Not enough gold ({price} needed).";
            messageText.color = Theme.WarningTextColor;
            return;
        }

        var party = PartyManager.Instance;
        if (!party.IsFull)
        {
            FinishRecruit(party.AddMember(candidate), UISound.PartyJoin);
            return;
        }

        UISfx.Play(UISound.Click);
        ShowReplaceView();
    }

    private void ShowReplaceView()
    {
        replaceTarget = null;
        replaceCards.Clear();
        foreach (Transform child in replaceList) Destroy(child.gameObject);

        foreach (var member in PartyManager.Instance.ActiveMembers)
        {
            if (member == null) continue;

            var captured = member;
            string hp = member.Health.IsDead ? "Fallen" : $"{member.Health.CurrentHP} / {member.Health.MaxHP} HP";
            var button = RuntimeUI.CreateButton(replaceList, $"{member.Data.CharacterName}\n<size=60%>{hp}</size>",
                new Vector2(300f, 300f), Theme.CardColor, 34f, Theme.CardSprite, UISound.Select);
            button.onClick.AddListener(() => SelectReplaceTarget(captured));
            replaceCards[member] = button.GetComponent<Image>();
        }

        confirmButton.interactable = false;
        messageText.text = "";
        offerView.SetActive(false);
        replaceView.SetActive(true);
    }

    private void SelectReplaceTarget(PartyMember member)
    {
        replaceTarget = member;
        foreach (var kvp in replaceCards)
            kvp.Value.color = kvp.Key == member ? Theme.CardSelectedColor : Theme.CardColor;

        confirmButton.interactable = true;
        messageText.text = $"Replace {member.Data.CharacterName} with {candidate.CharacterName}?";
        messageText.color = Theme.TextColor;
    }

    private void HandleConfirmReplace()
    {
        if (busy || replaceTarget == null) return;
        FinishRecruit(PartyManager.Instance.ReplaceMember(replaceTarget, candidate), UISound.Replace);
    }

    private void HandleLeaveClicked()
    {
        if (busy) return;
        Close();
    }

    // Only unlocks after the party change really succeeded
    private void FinishRecruit(bool success, UISound successSound)
    {
        if (!success)
        {
            UISfx.Play(UISound.Error);
            messageText.text = "Couldn't recruit that character.";
            messageText.color = Theme.WarningTextColor;
            return;
        }

        currency.SpendGold(price);
        UISfx.Play(successSound);
        CharacterUnlocks.Unlock(candidate);
        Close();
    }

    private void Close()
    {
        busy = true;
        panelRoot.SetActive(false);
        var callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }
}
