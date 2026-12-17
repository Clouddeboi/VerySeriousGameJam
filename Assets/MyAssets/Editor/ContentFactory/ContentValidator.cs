using System;
using System.Collections.Generic;
using System.Linq;

namespace CasinoDungeon.ContentFactory
{
    // Shared by validation, generation and export
    public class ContentReport
    {
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public int Created, Updated, Unchanged, Skipped;

        public bool HasErrors => Errors.Count > 0;
        public void Error(string id, string message) => Errors.Add($"[{id}] {message}");
        public void Warn(string id, string message) => Warnings.Add($"[{id}] {message}");
    }

    // Checks definitions only; never reads or writes assets.
    public static class ContentValidator
    {
        static readonly string[] Roles = { "Tank", "DPS", "Support" };
        static readonly string[] Categories = { "Buff", "Debuff" };
        static readonly string[] StackModes = { "StackDuration", "StackCount", "RefreshDuration", "ReplaceExisting" };
        static readonly string[] InteractionTypes = { "RemoveCompletely", "ReduceOneStack" };
        static readonly string[] ReelTypes = { "Weapon", "Element", "Modifier" };
        static readonly float[] ChartValues = { 0f, 0.5f, 1f, 2f };

        public static ContentReport Validate(ContentDatabase db)
        {
            var r = new ContentReport();
            foreach (var e in db.LoadErrors) r.Errors.Add(e);

            CheckIds(db, r);

            var weapons = Ids(db.Weapons);
            var elements = Ids(db.Elements);
            var modifiers = Ids(db.Modifiers);
            var effects = Ids(db.Effects);
            var passives = Ids(db.Passives);
            var reels = db.Reels.Where(x => x != null && !string.IsNullOrEmpty(x.id)).GroupBy(x => x.id).ToDictionary(g => g.Key, g => g.First());

            foreach (var w in db.Weapons)
            {
                if (w.baseDamage <= 0) r.Error(w.id, "baseDamage must be > 0.");
                if (w.baseHitCount < 1) r.Error(w.id, "baseHitCount must be >= 1.");
            }

            var seenTypes = new HashSet<string>();
            foreach (var e in db.Elements)
            {
                if (!Enum.TryParse(e.elementType, out ElementType _)) r.Error(e.id, $"Unknown elementType '{e.elementType}'.");
                else if (!seenTypes.Add(e.elementType)) r.Error(e.id, $"elementType '{e.elementType}' is used by more than one element.");
                Ref(r, e.id, "appliedEffectId", e.appliedEffectId, effects);
                Ref(r, e.id, "boostedWeaponId", e.boostedWeaponId, weapons);
                Range01(r, e.id, "appliedEffectChance", e.appliedEffectChance);
                if (!string.IsNullOrEmpty(e.appliedEffectId) && e.appliedEffectChance <= 0f)
                    r.Warn(e.id, "Has an applied effect but chance is 0.");
            }

            foreach (var m in db.Modifiers)
            {
                if (m.damageMultiplier < 0f) r.Error(m.id, "damageMultiplier cannot be negative.");
                if (m.hitCountOverride < 0) r.Error(m.id, "hitCountOverride cannot be negative.");
                Range01(r, m.id, "selfDamagePercent", m.selfDamagePercent);
                Range01(r, m.id, "lifestealPercent", m.lifestealPercent);
                Range01(r, m.id, "spreadDamagePercent", m.spreadDamagePercent);
                Ref(r, m.id, "selfAppliedEffectId", m.selfAppliedEffectId, effects);
            }

            foreach (var e in db.Effects)
            {
                if (!Categories.Contains(e.category)) r.Error(e.id, $"category must be one of {string.Join("/", Categories)} (was '{e.category}').");
                if (!StackModes.Contains(e.stacking)) r.Error(e.id, $"stacking must be one of {string.Join("/", StackModes)} (was '{e.stacking}').");
                if (e.durationTurns < 1) r.Error(e.id, "durationTurns must be >= 1.");
                if (e.maxStacks < 0) r.Error(e.id, "maxStacks cannot be negative.");
                if (e.tickDamageAmount < 0 || e.tickPercentMaxHP < 0f) r.Error(e.id, "Tick damage cannot be negative.");
                Range01(r, e.id, "tickPercentMaxHP", e.tickPercentMaxHP);
                Range01(r, e.id, "reflectPercent", e.reflectPercent);
                Range01(r, e.id, "healPercentMaxHP", e.healPercentMaxHP);
                if (e.outgoingDamageMultiplier < 0f || e.incomingDamageMultiplier < 0f) r.Error(e.id, "Damage multipliers cannot be negative.");
                if (e.escalatingTick && e.tickEscalationFactor <= 1f) r.Warn(e.id, "escalatingTick with tickEscalationFactor <= 1 will not escalate.");
                if (e.blocksDebuffs && e.category == "Debuff") r.Warn(e.id, "blocksDebuffs on a Debuff is unusual.");
                CheckElementName(r, e.id, "bonusDamageElement", e.bonusDamageElement);
                CheckElementName(r, e.id, "chanceBoostElement", e.chanceBoostElement);

                foreach (var b in e.blockedByEffectIds ?? new string[0]) Ref(r, e.id, "blockedByEffectIds", b, effects, true);
                foreach (var i in e.interactions ?? new EffectInteractionDef[0])
                {
                    Ref(r, e.id, "interactions.targetEffectId", i.targetEffectId, effects, true);
                    if (!InteractionTypes.Contains(i.interactionType)) r.Error(e.id, $"Unknown interactionType '{i.interactionType}'.");
                }
            }

            foreach (var rl in db.Reels)
            {
                if (!ReelTypes.Contains(rl.reelType)) { r.Error(rl.id, $"reelType must be one of {string.Join("/", ReelTypes)}."); continue; }
                if (!string.IsNullOrEmpty(rl.baseReelId))
                {
                    if (!reels.TryGetValue(rl.baseReelId, out var baseReel)) r.Error(rl.id, $"baseReelId references missing reel '{rl.baseReelId}'.");
                    else if (baseReel.reelType != rl.reelType) r.Error(rl.id, "baseReelId must be the same reel type.");
                    else if (!string.IsNullOrEmpty(baseReel.baseReelId)) r.Error(rl.id, "baseReelId cannot point at a reel that has its own baseReelId.");
                }
                if (!rl.isTemplate && string.IsNullOrEmpty(rl.ownerId)) r.Warn(rl.id, "Reel has no ownerId; it will be placed in Reels/Shared.");
                if (!string.IsNullOrEmpty(rl.ownerId) && !db.Characters.Any(c => c.id == rl.ownerId)) r.Error(rl.id, $"ownerId references missing character '{rl.ownerId}'.");

                var effective = db.EffectiveEntries(rl);
                if (effective.Count == 0) { r.Error(rl.id, "Reel has no entries."); continue; }

                var pool = rl.reelType == "Weapon" ? weapons : rl.reelType == "Element" ? elements : modifiers;
                var seen = new HashSet<string>();
                float total = 0f;
                foreach (var en in effective)
                {
                    Ref(r, rl.id, "symbolId", en.symbolId, pool, true);
                    if (!seen.Add(en.symbolId ?? "")) r.Error(rl.id, $"Duplicate entry '{en.symbolId}'.");
                    if (en.weight < 0f || float.IsNaN(en.weight)) r.Error(rl.id, $"Invalid weight {en.weight} for '{en.symbolId}'.");
                    else total += en.weight;
                }
                if (total <= 0f) r.Error(rl.id, "Total weight must be > 0.");
            }

            foreach (var c in db.Characters)
            {
                if (!Roles.Contains(c.role)) r.Error(c.id, $"role must be one of {string.Join("/", Roles)} (was '{c.role}').");
                if (c.maxHP <= 0) r.Error(c.id, "maxHP must be > 0.");
                if (c.damageMultiplier <= 0f) r.Error(c.id, "damageMultiplier must be > 0.");
                Ref(r, c.id, "weaponLockId", c.weaponLockId, weapons);
                foreach (var p in c.passiveIds ?? new string[0]) Ref(r, c.id, "passiveIds", p, passives, true);
                CheckReel(r, c.id, "weaponReelId", c.weaponReelId, "Weapon", reels);
                CheckReel(r, c.id, "elementReelId", c.elementReelId, "Element", reels);
                CheckReel(r, c.id, "modifierReelId", c.modifierReelId, "Modifier", reels);

                if (!string.IsNullOrEmpty(c.weaponLockId) && reels.TryGetValue(c.weaponReelId ?? "", out var wr)
                    && !db.EffectiveEntries(wr).Any(en => en.symbolId == c.weaponLockId && en.weight > 0f))
                    r.Warn(c.id, "Weapon lock is not on the weapon reel (or has weight 0).");

                var seenEl = new HashSet<string>();
                foreach (var a in c.damageReceived ?? new AffinityDef[0])
                {
                    if (!Enum.TryParse(a.element, out ElementType _)) r.Error(c.id, $"damageReceived: unknown element '{a.element}'.");
                    else if (!seenEl.Add(a.element)) r.Error(c.id, $"damageReceived: duplicate element '{a.element}'.");
                    if (!ChartValues.Contains(a.multiplier)) r.Error(c.id, $"damageReceived {a.element}: {a.multiplier} is not one of 0, 0.5, 1, 2.");
                }
                foreach (var el in db.Elements)
                    if (!seenEl.Contains(el.elementType ?? "")) r.Warn(c.id, $"No damageReceived entry for {el.elementType} (treated as x1).");
            }

            foreach (var p in db.Passives)
            {
                if (!Enum.TryParse(p.trigger, out PassiveTriggerType _)) r.Error(p.id, $"Unknown trigger '{p.trigger}'.");
                CheckElementName(r, p.id, "requiredElement", p.requiredElement);
                if (p.effects == null || p.effects.Length == 0) { r.Error(p.id, "Passive has no effects."); continue; }

                foreach (var fx in p.effects)
                {
                    if (!Enum.TryParse(fx.type, out PassiveEffectType type)) { r.Error(p.id, $"Unknown effect type '{fx.type}'."); continue; }
                    if (fx.durationOverride < 0) r.Error(p.id, "durationOverride cannot be negative.");
                    Range01(r, p.id, "healPercentMaxHP", fx.healPercentMaxHP);

                    switch (type)
                    {
                        case PassiveEffectType.ApplyBuffToSelf:
                        case PassiveEffectType.ApplyBuffToAllAllies:
                        case PassiveEffectType.ApplyBuffToRandomAlly:
                            Ref(r, p.id, "effectId", fx.effectId, effects, true);
                            break;
                        case PassiveEffectType.HealSelf:
                        case PassiveEffectType.HealLowestAllyPercent:
                            if (fx.healAmount <= 0 && fx.healPercentMaxHP <= 0f) r.Error(p.id, $"{fx.type} needs healAmount or healPercentMaxHP.");
                            break;
                        case PassiveEffectType.PercentDamageBonus:
                            if (fx.percentDamageBonus <= 0f) r.Error(p.id, "PercentDamageBonus needs percentDamageBonus.");
                            break;
                        case PassiveEffectType.GoldGainPercent:
                            if (fx.goldGainPercent <= 0f) r.Error(p.id, "GoldGainPercent needs goldGainPercent.");
                            break;
                        case PassiveEffectType.ElementBuffDebuff:
                            if (fx.elementTable == null || fx.elementTable.Length == 0) r.Error(p.id, "ElementBuffDebuff needs elementTable.");
                            foreach (var row in fx.elementTable ?? new ElementEffectDef[0])
                            {
                                CheckElementName(r, p.id, "elementTable.element", row.element);
                                Ref(r, p.id, "buffEffectId", row.buffEffectId, effects);
                                Ref(r, p.id, "debuffEffectId", row.debuffEffectId, effects);
                            }
                            break;
                        case PassiveEffectType.BeastForm:
                            if (fx.formRounds <= 0) r.Error(p.id, "BeastForm needs formRounds.");
                            if (fx.formHPMultiplier < 1f) r.Error(p.id, "BeastForm needs formHPMultiplier >= 1.");
                            Ref(r, p.id, "effectId", fx.effectId, effects);
                            foreach (var fid in fx.formEffectIds ?? new string[0]) Ref(r, p.id, "formEffectIds", fid, effects, true);
                            break;
                        case PassiveEffectType.BonePileRevive:
                            if (fx.reviveRounds <= 0) r.Error(p.id, "BonePileRevive needs reviveRounds.");
                            if (fx.healPercentMaxHP <= 0f) r.Error(p.id, "BonePileRevive needs healPercentMaxHP (HP on return).");
                            Ref(r, p.id, "effectId", fx.effectId, effects);
                            break;
                        case PassiveEffectType.GrantRandomPassive:
                            if (fx.randomPoolPassiveIds == null || fx.randomPoolPassiveIds.Length == 0) r.Error(p.id, "GrantRandomPassive needs randomPoolPassiveIds.");
                            foreach (var pid in fx.randomPoolPassiveIds ?? new string[0])
                            {
                                Ref(r, p.id, "randomPoolPassiveIds", pid, passives, true);
                                if (pid == p.id) r.Error(p.id, "randomPoolPassiveIds cannot contain the passive itself.");
                            }
                            break;
                        default:
                            r.Error(p.id, $"Effect type '{fx.type}' is not supported by the Content Factory.");
                            break;
                    }
                }
            }

            foreach (var s in db.Synergies)
            {
                Ref(r, s.id, "weaponId", s.weaponId, weapons);
                Ref(r, s.id, "elementId", s.elementId, elements);
                Ref(r, s.id, "modifierId", s.modifierId, modifiers);
                if (string.IsNullOrEmpty(s.weaponId) && string.IsNullOrEmpty(s.elementId) && string.IsNullOrEmpty(s.modifierId))
                    r.Error(s.id, "Synergy has no requirement; it would match every attack.");
                if (s.effects == null || s.effects.Length == 0) r.Error(s.id, "Synergy has no effects.");
                foreach (var fx in s.effects ?? new SynergyEffectDef[0])
                {
                    if (!Enum.TryParse(fx.type, out SynergyEffectType _)) { r.Error(s.id, $"Unknown synergy effect type '{fx.type}'."); continue; }
                    bool needsEffect = fx.type.Contains("Effect");
                    if (needsEffect) Ref(r, s.id, "effectId", fx.effectId, effects, true);
                    if (fx.type == "GrantModifier") Ref(r, s.id, "modifierId", fx.modifierId, modifiers, true);
                }
            }

            foreach (var it in db.Items)
            {
                if (!Enum.TryParse(it.rarity, out Rarity _)) r.Error(it.id, $"Unknown rarity '{it.rarity}'.");
                if (it.maxStack < 0) r.Error(it.id, "maxStack cannot be negative (0 = unlimited).");
                if (it.effects == null || it.effects.Length == 0) { r.Error(it.id, "Item has no effects."); continue; }
                foreach (var fx in it.effects)
                {
                    if (!Enum.TryParse(fx.type, out ItemEffectType _)) r.Error(it.id, $"Unknown effect type '{fx.type}'.");
                    if (!string.IsNullOrEmpty(fx.element) && !Enum.TryParse(fx.element, out ElementType _)) r.Error(it.id, $"Unknown element '{fx.element}'.");
                    Range01(r, it.id, "chance", fx.chance);
                    Ref(r, it.id, "effectId", fx.effectId, effects);
                    Ref(r, it.id, "modifierId", fx.modifierId, modifiers);
                }
            }

            return r;
        }

        static HashSet<string> Ids(IEnumerable<DefBase> defs) =>
            new HashSet<string>(defs.Where(d => d != null && !string.IsNullOrEmpty(d.id)).Select(d => d.id));

        static void CheckIds(ContentDatabase db, ContentReport r)
        {
            var seen = new HashSet<string>();
            foreach (var d in db.AllDefinitions())
            {
                if (d == null || string.IsNullOrWhiteSpace(d.id)) { r.Errors.Add($"A definition is missing its id (displayName '{d?.displayName}')."); continue; }
                if (!seen.Add(d.id)) r.Error(d.id, "Duplicate id.");
                if (string.IsNullOrWhiteSpace(d.displayName)) r.Error(d.id, "Missing displayName.");
            }
        }

        // Empty references are allowed unless required
        static void Ref(ContentReport r, string id, string field, string target, HashSet<string> pool, bool required = false)
        {
            if (string.IsNullOrEmpty(target))
            {
                if (required) r.Error(id, $"{field} is empty.");
                return;
            }
            if (!pool.Contains(target)) r.Error(id, $"{field} references missing content '{target}'.");
        }

        static void CheckReel(ContentReport r, string id, string field, string target, string type, Dictionary<string, ReelDef> reels)
        {
            if (string.IsNullOrEmpty(target)) { r.Error(id, $"{field} is required."); return; }
            if (!reels.TryGetValue(target, out var reel)) r.Error(id, $"{field} references missing reel '{target}'.");
            else if (reel.isTemplate) r.Error(id, $"{field} '{target}' is a template and is never generated.");
            else if (reel.reelType != type) r.Error(id, $"{field} '{target}' is a {reel.reelType} reel, expected {type}.");
        }

        static void CheckElementName(ContentReport r, string id, string field, string value)
        {
            if (!string.IsNullOrEmpty(value) && !Enum.TryParse(value, out ElementType _))
                r.Error(id, $"{field}: unknown element '{value}'.");
        }

        static void Range01(ContentReport r, string id, string field, float v)
        {
            if (v < 0f || v > 1f || float.IsNaN(v)) r.Error(id, $"{field} must be between 0 and 1 (was {v}).");
        }
    }
}
