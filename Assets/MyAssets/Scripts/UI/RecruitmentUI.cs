using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Recruitment room: offers one character, then adds them (or replaces a member when the party is full).
// The layout is real scene objects (Tools > UI > Recruitment > Build); this only fills data and handles clicks.
public class RecruitmentUI : MonoBehaviour
{
    [Header("Scene references")]
    [Tooltip("Canvas object, hidden until a recruitment room opens")]
    public GameObject Panel;
    public GameObject OfferView;
    public GameObject ReplaceView;
    public Image Portrait;
    public TMP_Text TitleText;
    public TMP_Text InfoText;
    public TMP_Text MessageText;
    public RectTransform ReplaceList;
    public CardView ReplaceCardPrefab;
    public Button ConfirmButton;
    public Button RecruitButton;
    public TMP_Text RecruitLabel;
    public Button LeaveButton;
    public Button BackButton;

    [Header("Colours")]
    public Color CardColor = Color.white;
    public Color CardSelectedColor = Color.white;
    public Color TextColor = Color.white;
    public Color WarningTextColor = Color.red;

    private readonly Dictionary<PartyMember, CardView> replaceCards = new Dictionary<PartyMember, CardView>();
    private Character candidate;
    private PartyMember replaceTarget;
    private System.Action onClosed;
    private bool busy;
    private bool wired;

    private CurrencySystem currency;
    private int price;

    private void Awake()
    {
        if (Panel != null) Panel.SetActive(false);
    }

    private void Wire()
    {
        wired = true;
        RecruitButton.onClick.AddListener(HandleRecruitClicked);
        LeaveButton.onClick.AddListener(HandleLeaveClicked);
        ConfirmButton.onClick.AddListener(HandleConfirmReplace);
        BackButton.onClick.AddListener(() =>
        {
            if (busy) return;
            ReplaceView.SetActive(false);
            OfferView.SetActive(true);
            MessageText.text = "";
        });
    }

    public void Open(CurrencySystem currencySystem, System.Action onDone)
    {
        if (Panel == null)
        {
            Debug.LogError("[Recruitment] UI not built. Run Tools > UI > Recruitment > Build in the Game scene.");
            onDone?.Invoke();
            return;
        }

        currency = currencySystem;
        var roster = CharacterRoster.Instance;
        candidate = PickCandidate(roster);
        if (candidate == null)
        {
            Debug.Log("[Recruitment] Nobody available to recruit — skipping room.");
            onDone?.Invoke();
            return;
        }

        if (!wired) Wire();

        onClosed = onDone;
        busy = false;
        replaceTarget = null;
        MessageText.text = "";

        Portrait.sprite = candidate.Portrait;
        Portrait.enabled = candidate.Portrait != null;
        price = RunState.RecruitPrice(candidate);
        InfoText.text = RuntimeUI.DescribeCharacter(candidate);
        TitleText.text = $"A traveller offers to join you for {price} gold";
        RecruitLabel.text = $"Recruit ({price}g)";

        RecruitButton.interactable = true;
        LeaveButton.interactable = true;
        OfferView.SetActive(true);
        ReplaceView.SetActive(false);
        Panel.SetActive(true);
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

    private void HandleRecruitClicked()
    {
        if (busy) return;

        if (currency == null || currency.Gold < price)
        {
            UISfx.Play(UISound.Error);
            MessageText.text = $"Not enough gold ({price} needed).";
            MessageText.color = WarningTextColor;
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
        foreach (Transform child in ReplaceList) Destroy(child.gameObject);

        foreach (var member in PartyManager.Instance.ActiveMembers)
        {
            if (member == null) continue;

            var captured = member;
            string hp = member.Health.IsDead ? "Fallen" : $"{member.Health.CurrentHP} / {member.Health.MaxHP} HP";
            var card = Instantiate(ReplaceCardPrefab, ReplaceList);
            card.Label.text = $"{member.Data.CharacterName}\n<size=60%>{hp}</size>";
            card.Background.color = CardColor;
            card.Button.onClick.AddListener(() => SelectReplaceTarget(captured));
            replaceCards[member] = card;
        }

        ConfirmButton.interactable = false;
        MessageText.text = "";
        OfferView.SetActive(false);
        ReplaceView.SetActive(true);
    }

    private void SelectReplaceTarget(PartyMember member)
    {
        replaceTarget = member;
        foreach (var kvp in replaceCards)
            kvp.Value.Background.color = kvp.Key == member ? CardSelectedColor : CardColor;

        ConfirmButton.interactable = true;
        MessageText.text = $"Replace {member.Data.CharacterName} with {candidate.CharacterName}?";
        MessageText.color = TextColor;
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
            MessageText.text = "Couldn't recruit that character.";
            MessageText.color = WarningTextColor;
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
        Panel.SetActive(false);
        var callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }
}
