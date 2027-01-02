using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class CombatStateMachine : MonoBehaviour
{
    public SlotMachineSystem SlotMachine;
    public AttackExecutionSystem AttackExecution;
    public RoomSystem RoomSystem;
    public JackpotDetectionSystem JackpotSystem;
    public SlotMachineUI SlotUI;
    public EnemyActionWheelVisual ActionWheel;
    public FloatingTextSpawner TextSpawner;
    public GameStateManager GameStateManager;
    public BuffDebuffSystem BuffDebuff;
    public DamageSystem DamageSystem;
    public SynergyResolver SynergyResolver;
    public PartyPassiveHandler PassiveHandler;
    public EnemyAIExecutor EnemyExecutor;

    public List<EnemyAI> Enemies = new List<EnemyAI>();
    public EnemyAI CurrentTarget { get; private set; }

    private int currentPartyTurnIndex = 0;
    private readonly HashSet<PartyMember> skippedThisRound = new HashSet<PartyMember>();

    private PartyMember CurrentPartyMember
    {
        get
        {
            var members = PartyManager.Instance.ActiveMembers;
            if (currentPartyTurnIndex >= 0 && currentPartyTurnIndex < members.Count)
                return members[currentPartyTurnIndex];
            return null;
        }
    }

    [Header("Input")]
    public KeyCode SkipTurnKey = KeyCode.W;

    [Header("Turn Pacing")]
    public float DelayBeforeEnemyTurn = 0.6f;
    public float DelayBetweenEnemyAttacks = 0.4f;
    public float DelayBeforeVictory = 1f;

    public CombatState CurrentState { get; private set; }

    public PartyMember ActivePartyMember => CurrentPartyMember;

    public void StartCombat(List<EnemyAI> enemies)
    {
        Enemies = enemies;
        ItemEffects.Enemies = enemies;
        currentPartyTurnIndex = 0;
        SkipDeadPartyMembers();

        CurrentTarget = null;

        LoadCurrentPartyMemberReels();
        SlotUI.RefreshLockIcons();
        SlotUI.ResetReelsToIdle();

        BuffDebuff.DeferNewBuffTicks = false;
        PassiveHandler.HandleCombatStart(enemies);

        CurrentState = CombatState.SelectingTarget;
        Debug.Log($"[Combat] Combat started. {CurrentPartyMember?.Data.CharacterName}'s turn — select a target.");
    }

    private void Update()
    {
        if (JournalUI.IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Space)) PlayerSpinAndAttack();
        else if (Input.GetKeyDown(SkipTurnKey)) SkipTurn();
    }

    public bool CanSkipTurn => (CurrentState == CombatState.SelectingTarget || CurrentState == CombatState.PlayerTurn) && CurrentPartyMember != null;

    // Passes the turn without attacking. Buffs and debuffs still tick at the end of the round as normal
    public void SkipTurn()
    {
        if (!CanSkipTurn) return;
        var member = CurrentPartyMember;
        Debug.Log($"[Combat] {member.Data.CharacterName} skips their turn.");
        TextSpawner.SpawnSlotResultText($"{member.Data.CharacterName} skips", member.transform.position + Vector3.up * 1f);
        AudioManager.Instance.PlaySkipTurn();
        AdvancePartyTurn();
    }

    // The previous target stays selected for the next turn so the player can spin straight away
    private void KeepTargetIfAlive()
    {
        bool alive = CurrentTarget != null && !CurrentTarget.Health.IsDead && Enemies.Contains(CurrentTarget);
        if (!alive) CurrentTarget = null;
        CurrentState = alive ? CombatState.PlayerTurn : CombatState.SelectingTarget;
    }

    public void SelectTarget(EnemyAI enemy)
    {
        if (CurrentState != CombatState.SelectingTarget && CurrentState != CombatState.PlayerTurn) return;
        if (enemy.Health.IsDead) return;

        if (CurrentTarget == enemy)
        {
            CurrentTarget = null;
            CurrentState = CombatState.SelectingTarget;
            Debug.Log("[Combat] Target deselected.");
            return;
        }

        CurrentTarget = enemy;
        CurrentState = CombatState.PlayerTurn;
        Debug.Log($"[Combat] {CurrentPartyMember?.Data.CharacterName} targeting {enemy.Data.EnemyName}");
    }

    public void PlayerSpinAndAttack()
    {
        if (CurrentState != CombatState.PlayerTurn || CurrentTarget == null) return;
        if (CurrentPartyMember == null || CurrentPartyMember.Health.IsDead)
        {
            AdvancePartyTurn();
            return;
        }

        cricketUsed = false;
        ouroborosUsed = false;
        inBonusSpin = false;
        SpinNow();
    }

    // Cricket and Ouroboros each grant at most one extra spin per turn
    private bool cricketUsed;
    private bool ouroborosUsed;
    // Extra spins from items can't trigger further item spins (Cricket and Ouroboros excepted)
    private bool inBonusSpin;

    private bool TryBonusSpin(PartyMember attacker, bool wasMiss, bool wasKill, ElementType element)
    {
        if (attacker == null || attacker.Health.IsDead) return false;

        if (wasMiss && !cricketUsed && ItemEffects.TryCricket(attacker, BuffDebuff))
        {
            cricketUsed = true;
        }
        else if (wasKill && !ouroborosUsed && ItemEffects.TryOuroboros(attacker))
        {
            var living = Enemies.FindAll(e => e != null && !e.Health.IsDead);
            if (living.Count == 0) return false;
            ouroborosUsed = true;
            CurrentTarget = living[Random.Range(0, living.Count)];
        }
        else if (!inBonusSpin && ItemEffects.TryExtraSpin(attacker, element, CurrentTarget))
        {
        }
        else return false;

        inBonusSpin = true;
        SlotUI.ResetReelsToIdle();
        SpinNow();
        return true;
    }

    private void SpinNow()
    {
        CurrentState = CombatState.ResolvingPlayerAttack;
        SpinFor(CurrentPartyMember, CurrentTarget, false, OnPlayerAttackResolved);
    }

    // One full spin and attack for attacker at target. Reactions (outside the player's turn) skip the turn bookkeeping.
    private void SpinFor(PartyMember attacker, EnemyAI target, bool reaction,
        System.Action<bool, bool, ElementType> onResolved)
    {
        if (reaction) SlotMachine.LoadCharacter(attacker.Data);
        SlotResult result = SlotMachine.Spin();
        bool preJackpot = JackpotSystem.Detect(result) != JackpotType.None
            || SynergyResolver.Resolve(result).MatchedSynergies.Count > 0;
        SlotMachine.ApplyItemRules(ref result, target.Data, preJackpot);

        SlotUI.PlaySpinAnimation(result, SlotMachine.IsWeaponLocked, () =>
        {
            var synergies = SynergyResolver.Resolve(result);

            bool isCrit = result.Modifier != null && result.Modifier.IsCrit;
            ElementType element = result.Element?.Type ?? ElementType.None;

            var passiveBonuses = PassiveHandler.EvaluateOffensivePassives(
                attacker, target, element, isCrit);

            Attack attack = AttackBuilder.Build(result, synergies,
                passiveBonuses, attacker.Data);
            attack.Source = attacker.Health;
            attack.Owner = attacker.Data;
            ItemEffects.ModifyAttack(ref attack, target);
            if (result.Element != null) Journal.DiscoverElement(result.Element.Type);
            Journal.DiscoverModifier(result.Modifier);

            JackpotType jackpot = JackpotSystem.Detect(result);
            JackpotSystem.TriggerVisuals(jackpot);
            int jackpots = (jackpot != JackpotType.None ? 1 : 0) + synergies.MatchedSynergies.Count;
            if (jackpots > 0) SlotUI.ShowJackpotText(jackpots);
            bool isJackpot = jackpots > 0;
            ItemEffects.OnSpinResolved(attacker, isJackpot);

            if (synergies.MatchedSynergies.Count > 0)
            {
                for (int i = 0; i < synergies.MatchedSynergies.Count; i++)
                {
                    AudioManager.Instance.PlaySFX(synergies.MatchedSynergies[i].TriggerSFX);
                    Journal.DiscoverSynergy(synergies.MatchedSynergies[i]);
                }
            }

            if (!attack.Misses)
                foreach (var debuff in passiveBonuses.DebuffsToApplyToTarget)
                    BuffDebuff.ApplyEffect(target.Health, debuff);

            foreach (var buff in passiveBonuses.BuffsToApplyToSelf)
                BuffDebuff.ApplyEffect(attacker.Health, buff);

            attacker.PlayAttackAnimation();
            AudioManager.Instance.PlayPlayerAttack(attacker.Data?.AttackSFX);
            if (!reaction) BuffDebuff.DeferNewBuffTicks = true;
            AttackExecution.Execute(attack, target.Health,
                synergies, Enemies, target.Data,
                () => onResolved(attack.Misses,
                    result.Modifier != null && result.Modifier.IsConfusion,
                    result.Element != null ? result.Element.Type : ElementType.None));
        });
    }

    // Vengeful Soul and Angel's Tear: each queued member spins once at its target
    private IEnumerator RunReactions()
    {
        var queue = ItemEffects.Reactions;
        while (queue.Count > 0)
        {
            var reaction = queue[0];
            queue.RemoveAt(0);
            if (reaction.Who == null || reaction.Who.Health.IsDead) continue;

            var target = reaction.Target;
            if (target == null || target.Health.IsDead)
            {
                var living = Enemies.FindAll(e => e != null && !e.Health.IsDead);
                if (living.Count == 0) yield break;
                target = living[Random.Range(0, living.Count)];
            }

            SlotUI.ResetReelsToIdle();
            bool done = false;
            var who = reaction.Who;
            SpinFor(who, target, true, (miss, confusion, element) =>
            {
                bool killed = target.Health.IsDead;
                ItemEffects.OnAttackResolved(who, miss, killed ? target : null);
                if (killed) HandleEnemyDeath(target);
                done = true;
            });
            yield return new WaitUntil(() => done);
            yield return new WaitForSeconds(DelayBetweenEnemyAttacks);
            if (TryFinishWithVictory()) yield break;
        }
    }

    private void OnPlayerAttackResolved(bool wasMiss, bool wasConfusion, ElementType element)
    {
        var attacker = CurrentPartyMember;
        EnemyAI killed = CurrentTarget != null && CurrentTarget.Health.IsDead ? CurrentTarget : null;
        ItemEffects.OnAttackResolved(attacker, wasMiss, killed);

        if (!wasMiss)
            PassiveHandler.HandleAttackResolved(attacker, CurrentTarget, element, wasConfusion, Enemies);

        if (wasMiss) PassiveHandler.Fire(PassiveTriggerType.OnMiss, attacker);
        if (wasConfusion) PassiveHandler.Fire(PassiveTriggerType.OnConfusionRolled, attacker);

        if (CurrentTarget != null && CurrentTarget.Health.IsDead)
        {
            HandleEnemyDeath(CurrentTarget);
            PassiveHandler.Fire(PassiveTriggerType.OnKill, attacker);
        }

        if (TryFinishWithVictory()) return;

        if (TryBonusSpin(attacker, wasMiss, killed != null, element)) return;

        AdvancePartyTurn();
    }

    private void AdvancePartyTurn()
    {
        currentPartyTurnIndex++;
        SkipDeadPartyMembers();

        if (currentPartyTurnIndex >= PartyManager.Instance.ActiveMembers.Count)
        {
            currentPartyTurnIndex = 0;
            CurrentState = CombatState.EnemyTurn;
            StartCoroutine(EnemyTurnWithDelay());
        }
        else
        {
            BuffDebuff.DeferNewBuffTicks = false;
            KeepTargetIfAlive();
            LoadCurrentPartyMemberReels();
            SlotUI.RefreshLockIcons();
            SlotUI.ResetReelsToIdle();
            AudioManager.Instance.PlaySpinReady();
            Debug.Log($"[Combat] {CurrentPartyMember?.Data.CharacterName}'s turn.");
        }
    }

    private IEnumerator EnemyTurnWithDelay()
    {
        yield return new WaitForSeconds(DelayBeforeEnemyTurn);
        yield return RunEnemyTurnSequence();
    }

    private IEnumerator RunEnemyTurnSequence()
    {
        CurrentState = CombatState.ResolvingEnemyAttack;

        // Snapshot so enemies can be removed from Enemies without breaking iteration
        foreach (var enemy in new List<EnemyAI>(Enemies))
        {
            if (enemy == null || enemy.Health.IsDead) continue;

            if (BuffDebuff.IsActionPrevented(enemy.Health))
            {
                Debug.Log($"[Combat] {enemy.Data.EnemyName} is frozen and can't attack!");
                BuffDebuff.TickEffects(enemy.Health);
                yield return new WaitForSeconds(DelayBetweenEnemyAttacks);
                if (TryFinishWithVictory()) yield break;
                continue;
            }

            ActionWheel.transform.position = enemy.transform.position + Vector3.down * 1f;
            ActionWheel.Setup(enemy.Data);

            EnemyActionType chosenAction = EnemyActionWheel.PickAction(enemy.Data);
            var slices = EnemyActionWheel.BuildSlices(enemy.Data);
            float landingAngle = EnemyActionWheel.GetLandingAngle(slices, chosenAction);

            bool wheelDone = false;
            ActionWheel.SpinAndLand(landingAngle, () => wheelDone = true);
            yield return new WaitUntil(() => wheelDone);

            TextSpawner.SpawnActionResultText(chosenAction,
                ActionWheel.transform.position + Vector3.up * 0.5f);

            yield return EnemyExecutor.ExecuteAction(enemy, chosenAction, Enemies);
            BuffDebuff.TickEffects(enemy.Health);

            yield return new WaitForSeconds(DelayBetweenEnemyAttacks);

            yield return RunReactions();
            if (TryFinishWithVictory()) yield break;

            if (!PartyManager.Instance.IsPartyAlive())
            {
                CurrentState = CombatState.Defeat;
                Debug.Log("[Combat] Defeat...");
                GameStateManager.SetGameOver(GameOverReason.Defeat);
                yield break;
            }

            if (TryFinishWithVictory()) yield break;
        }

        foreach (var member in PartyManager.Instance.ActiveMembers)
        {
            if (member != null && !member.Health.IsDead
                && !skippedThisRound.Contains(member)
                && !BuffDebuff.IsActionPrevented(member.Health))
                BuffDebuff.TickEffects(member.Health);
            PassiveHandler.Fire(PassiveTriggerType.OnTurnEnd, member);
            ItemEffects.OnRoundEnd(member);
        }
        foreach (var member in PartyManager.Instance.ActiveMembers)
            if (member != null) member.TickBonePile();
        skippedThisRound.Clear();
        BuffDebuff.DeferNewBuffTicks = false;

        if (TryFinishWithVictory()) yield break;

        currentPartyTurnIndex = 0;
        SkipDeadPartyMembers();

        if (!PartyManager.Instance.IsPartyAlive())
        {
            CurrentState = CombatState.Defeat;
            Debug.Log("[Combat] Defeat...");
            GameStateManager.SetGameOver(GameOverReason.Defeat);
            yield break;
        }

        foreach (var m in PartyManager.Instance.ActiveMembers)
            if (m != null && m.Health.ImmuneRounds > 0) m.Health.ImmuneRounds--;

        // Every living member was prevented from acting: go straight to the next enemy turn
        if (currentPartyTurnIndex >= PartyManager.Instance.ActiveMembers.Count)
        {
            currentPartyTurnIndex = 0;
            yield return new WaitForSeconds(DelayBeforeEnemyTurn);
            yield return RunEnemyTurnSequence();
            yield break;
        }

        KeepTargetIfAlive();
        LoadCurrentPartyMemberReels();
        SlotUI.RefreshLockIcons();
        SlotUI.ResetReelsToIdle();
        AudioManager.Instance.PlaySpinReady();
        Debug.Log($"[Combat] New round. {CurrentPartyMember?.Data.CharacterName}'s turn — select a target.");
    }

    private void SkipDeadPartyMembers()
    {
        var members = PartyManager.Instance.ActiveMembers;
        while (currentPartyTurnIndex < members.Count)
        {
            var m = members[currentPartyTurnIndex];
            if (m != null && !m.Health.IsDead)
            {
                if (!BuffDebuff.IsActionPrevented(m.Health)) break;

                // Skipped turn: effects tick now (mirrors enemies), and are skipped at round end
                Debug.Log($"[Combat] {m.Data.CharacterName} can't act and skips their turn!");
                TextSpawner.SpawnSlotResultText($"{m.Data.CharacterName} can't act!",
                    m.transform.position + Vector3.up * 1f);
                BuffDebuff.TickEffects(m.Health);
                skippedThisRound.Add(m);
            }
            currentPartyTurnIndex++;
        }
    }

    private void LoadCurrentPartyMemberReels()
    {
        SlotMachine.ResetAllLocks();
        SlotMachine.LoadCharacter(CurrentPartyMember?.Data);
    }

    private void HandleEnemyDeath(EnemyAI enemy)
    {
        Debug.Log($"[Combat] {enemy.Data.EnemyName} died.");
        CurrentTarget = null;
    }

    // Drops defeated enemies from the active list (their objects are destroyed on death),
    // then ends combat if none remain.
    private bool TryFinishWithVictory()
    {
        Enemies.RemoveAll(e => e == null || e.Health.IsDead);
        if (CurrentTarget == null || CurrentTarget.Health.IsDead) CurrentTarget = null;

        if (Enemies.Count > 0) return false;
        if (CurrentState == CombatState.Victory) return true; // already waiting on the victory delay

        CurrentState = CombatState.Victory;
        StartCoroutine(FinishVictory());
        return true;
    }

    // Short pause so the killing blow and its icons can be seen before rewards appear
    private IEnumerator FinishVictory()
    {
        yield return new WaitForSeconds(DelayBeforeVictory);
        foreach (var m in PartyManager.Instance.ActiveMembers)
            if (m != null) { m.ReviveFromBonePile(true); m.EndBeastForm(null); }
        Debug.Log("[Combat] Victory!");
        BuffDebuff.ClearBattleEffects();
        RoomSystem.OnCombatVictory();
    }
}