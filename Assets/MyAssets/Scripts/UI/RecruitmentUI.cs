using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Recruitment room: offers one character, then adds them (or replaces a member when the party is full).
// The UI is built in code the first time it's needed, so no scene setup is required.
public class RecruitmentUI : MonoBehaviour
{
    private static readonly Color CardNormal = new Color(0.25f, 0.3f, 0.45f, 1f);
    private static readonly Color CardSelected = new Color(0.85f, 0.65f, 0.15f, 1f);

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

    public void Open(System.Action onDone)
    {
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
        infoText.text = RuntimeUI.DescribeCharacter(candidate);
        titleText.text = "A traveller offers to join you";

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
            if (c == null || PartyManager.Instance.Contains(c)) continue;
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

        var dim = RuntimeUI.CreatePanel(canvas.transform, "Dim", new Color(0f, 0f, 0f, 0.75f));
        RuntimeUI.Stretch(dim);

        var panel = RuntimeUI.CreatePanel(dim, "Panel", new Color(0.12f, 0.12f, 0.18f, 1f));
        RuntimeUI.Anchor(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 820f));
        panel.pivot = new Vector2(0.5f, 0.5f);

        titleText = RuntimeUI.CreateText(panel, "", 50f, TextAlignmentOptions.Center, Color.white);
        RuntimeUI.Anchor(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1300f, 80f));

        messageText = RuntimeUI.CreateText(panel, "", 28f, TextAlignmentOptions.Center, new Color(1f, 0.5f, 0.4f));
        RuntimeUI.Anchor(messageText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1300f, 40f));

        BuildOfferView(panel);
        BuildReplaceView(panel);
    }

    private void BuildOfferView(RectTransform panel)
    {
        var view = RuntimeUI.CreatePanel(panel, "OfferView", Color.clear);
        RuntimeUI.Stretch(view);
        offerView = view.gameObject;

        var portraitRt = RuntimeUI.CreatePanel(view, "Portrait", Color.white);
        RuntimeUI.Anchor(portraitRt, new Vector2(0f, 1f), new Vector2(60f, -130f), new Vector2(380f, 380f));
        portrait = portraitRt.GetComponent<Image>();
        portrait.preserveAspect = true;

        infoText = RuntimeUI.CreateText(view, "", 30f, TextAlignmentOptions.TopLeft, Color.white);
        RuntimeUI.Anchor(infoText.rectTransform, new Vector2(1f, 1f), new Vector2(-60f, -130f), new Vector2(800f, 520f));
        infoText.enableWordWrapping = true;

        recruitButton = RuntimeUI.CreateButton(view, "Recruit", new Vector2(320f, 80f), new Color(0.2f, 0.6f, 0.3f, 1f), 38f);
        RuntimeUI.Anchor(recruitButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-200f, 30f), new Vector2(320f, 80f));
        recruitButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        recruitButton.onClick.AddListener(HandleRecruitClicked);

        leaveButton = RuntimeUI.CreateButton(view, "Leave", new Vector2(320f, 80f), new Color(0.5f, 0.25f, 0.25f, 1f), 38f);
        RuntimeUI.Anchor(leaveButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(200f, 30f), new Vector2(320f, 80f));
        leaveButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        leaveButton.onClick.AddListener(HandleLeaveClicked);
    }

    private void BuildReplaceView(RectTransform panel)
    {
        var view = RuntimeUI.CreatePanel(panel, "ReplaceView", Color.clear);
        RuntimeUI.Stretch(view);
        replaceView = view.gameObject;

        var prompt = RuntimeUI.CreateText(view, "", 34f, TextAlignmentOptions.Center, Color.white);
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

        confirmButton = RuntimeUI.CreateButton(view, "Confirm Replace", new Vector2(420f, 80f), new Color(0.2f, 0.6f, 0.3f, 1f), 36f);
        RuntimeUI.Anchor(confirmButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-240f, 30f), new Vector2(420f, 80f));
        confirmButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
        confirmButton.onClick.AddListener(HandleConfirmReplace);

        var back = RuntimeUI.CreateButton(view, "Back", new Vector2(320f, 80f), new Color(0.5f, 0.25f, 0.25f, 1f), 36f);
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

        var party = PartyManager.Instance;
        if (!party.IsFull)
        {
            FinishRecruit(party.AddMember(candidate));
            return;
        }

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
                new Vector2(300f, 300f), CardNormal, 34f);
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
            kvp.Value.color = kvp.Key == member ? CardSelected : CardNormal;

        confirmButton.interactable = true;
        messageText.text = $"Replace {member.Data.CharacterName} with {candidate.CharacterName}?";
        messageText.color = Color.white;
    }

    private void HandleConfirmReplace()
    {
        if (busy || replaceTarget == null) return;
        FinishRecruit(PartyManager.Instance.ReplaceMember(replaceTarget, candidate));
    }

    private void HandleLeaveClicked()
    {
        if (busy) return;
        Close();
    }

    // Only unlocks after the party change really succeeded
    private void FinishRecruit(bool success)
    {
        if (!success)
        {
            messageText.text = "Couldn't recruit that character.";
            messageText.color = new Color(1f, 0.5f, 0.4f);
            return;
        }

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
