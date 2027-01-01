using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CasinoDungeon.ContentFactory
{
    [Flags]
    public enum ContentCategory
    {
        Effects = 1, Weapons = 2, Elements = 4, Modifiers = 8, Reels = 16, Characters = 32, Synergies = 64,         Passives = 128, Items = 256,
                All = Effects | Weapons | Elements | Modifiers | Reels | Characters | Synergies | Passives | Items
    }

    // Creates missing assets and updates owned ones from the definitions.
    // Only gameplay fields are written through SerializedObject, so icons, portraits,
    // animations and any other manually assigned fields are never touched.
    public class ContentGenerator
    {
        readonly ContentDatabase db;
        readonly ContentRegistry registry;
        readonly ContentReport report;

        ContentGenerator(ContentDatabase db, ContentRegistry registry, ContentReport report)
        {
            this.db = db; this.registry = registry; this.report = report;
        }

        public static ContentReport Run(ContentDatabase db, ContentRegistry registry, ContentCategory categories)
        {
            var report = ContentValidator.Validate(db);
            if (report.HasErrors) return report; // nothing is written while definitions are invalid

            var gen = new ContentGenerator(db, registry, report);
            if (categories.HasFlag(ContentCategory.Effects)) gen.Effects();
            if (categories.HasFlag(ContentCategory.Weapons)) gen.Weapons();
            if (categories.HasFlag(ContentCategory.Elements)) gen.Elements();
            if (categories.HasFlag(ContentCategory.Modifiers)) gen.Modifiers();
            if (categories.HasFlag(ContentCategory.Reels)) gen.Reels();
            if (categories.HasFlag(ContentCategory.Passives)) gen.Passives();
            if (categories.HasFlag(ContentCategory.Characters)) gen.Characters();
            if (categories.HasFlag(ContentCategory.Synergies)) gen.Synergies();
            if (categories.HasFlag(ContentCategory.Items)) gen.Items();

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            return report;
        }

        // Deletes only assets the factory created itself. Adopted (pre-existing) assets and
        // anything outside the Generated folder are never deleted.
        public static int DeleteGenerated(ContentRegistry registry)
        {
            int deleted = 0;
            foreach (var entry in registry.Entries.ToList())
            {
                if (entry.adopted) continue;
                string path = AssetDatabase.GUIDToAssetPath(entry.guid);
                if (!string.IsNullOrEmpty(path) && path.StartsWith(ContentRegistry.GeneratedRoot + "/") && AssetDatabase.DeleteAsset(path))
                    deleted++;
                registry.Unregister(entry.id);
            }
            AssetDatabase.SaveAssets();
            return deleted;
        }

        // ---------- Asset lifecycle ----------

        // Returns the owned asset, adopting an existing one by name or creating a new one
        T Ensure<T>(DefBase def, string folder, out bool created) where T : ScriptableObject
        {
            created = false;
            var asset = registry.Resolve<T>(def.id);
            if (asset != null)
            {
                MoveIfMisplaced(def.id, asset, folder);
                return asset;
            }

            if (!string.IsNullOrEmpty(def.adoptAssetName))
            {
                asset = registry.FindExistingByName<T>(def.adoptAssetName, out string problem);
                if (problem != null) report.Warn(def.id, problem);
                if (asset != null)
                {
                    registry.Register(def.id, asset, true);
                    return asset;
                }
            }

            string dir = EnsureFolder(folder);
            asset = ScriptableObject.CreateInstance<T>();
            asset.name = def.id;
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{dir}/{def.id}.asset"));
            registry.Register(def.id, asset, false);
            created = true;
            return asset;
        }

        // Generated assets follow their definition into the right folder; adopted assets stay where they are
        void MoveIfMisplaced(string id, UnityEngine.Object asset, string folder)
        {
            var entry = registry.Find(id);
            if (entry == null || entry.adopted) return;

            string path = AssetDatabase.GetAssetPath(asset);
            string dir = EnsureFolder(folder);
            if (Path.GetDirectoryName(path).Replace('\\', '/') == dir) return;

            string error = AssetDatabase.MoveAsset(path, AssetDatabase.GenerateUniqueAssetPath($"{dir}/{Path.GetFileName(path)}"));
            if (!string.IsNullOrEmpty(error)) report.Warn(id, $"Could not move asset: {error}");
        }

        static string Safe(string name) => string.Concat(name.Where(char.IsLetterOrDigit));

        string ReelFolder(ReelDef d)
        {
            var owner = db.Characters.FirstOrDefault(c => c.id == d.ownerId);
            return owner == null ? "Reels/Shared" : $"Reels/{Safe(owner.displayName)}";
        }

        static string EnsureFolder(string folder)
        {
            string path = $"{ContentRegistry.GeneratedRoot}/{folder}";
            string parent = "Assets";
            foreach (string part in path.Substring("Assets/".Length).Split('/'))
            {
                string next = $"{parent}/{part}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(parent, part);
                parent = next;
            }
            return path;
        }

        void Finish(UnityEngine.Object asset, SerializedObject so, bool created)
        {
            bool changed = so.ApplyModifiedPropertiesWithoutUndo();
            if (created) report.Created++;
            else if (changed) report.Updated++;
            else report.Unchanged++;
            if (created || changed) EditorUtility.SetDirty(asset);
        }

        // ---------- Property helpers ----------

        SerializedProperty Prop(SerializedObject so, string id, string name)
        {
            var p = so.FindProperty(name);
            if (p == null) report.Error(id, $"Asset type has no serialized field '{name}'.");
            return p;
        }

        void Set(SerializedObject so, string id, string name, int v) { var p = Prop(so, id, name); if (p != null) p.intValue = v; }
        void Set(SerializedObject so, string id, string name, float v) { var p = Prop(so, id, name); if (p != null) p.floatValue = v; }
        void Set(SerializedObject so, string id, string name, bool v) { var p = Prop(so, id, name); if (p != null) p.boolValue = v; }
        void Set(SerializedObject so, string id, string name, string v) { var p = Prop(so, id, name); if (p != null) p.stringValue = v ?? ""; }

        void SetEnum(SerializedObject so, string id, string name, string value)
        {
            var p = Prop(so, id, name);
            if (p == null) return;
            if (string.IsNullOrEmpty(value)) value = "None";
            int index = Array.IndexOf(p.enumNames, value);
            if (index < 0) report.Error(id, $"'{value}' is not a valid value for {name}.");
            else p.enumValueIndex = index;
        }

        // Empty reference id clears the field, an unresolved id leaves it untouched and reports an error
        void SetRef<T>(SerializedObject so, string id, string name, string targetId) where T : UnityEngine.Object
        {
            var p = Prop(so, id, name);
            if (p == null) return;
            if (string.IsNullOrEmpty(targetId)) { p.objectReferenceValue = null; return; }
            var target = registry.Resolve<T>(targetId);
            if (target == null) report.Error(id, $"{name}: '{targetId}' has not been generated yet. Generate that category first.");
            else p.objectReferenceValue = target;
        }

        // ---------- Categories ----------

        void Effects()
        {
            var ensured = db.Effects.Select(d => (def: d, asset: Ensure<EffectDataSO>(d, d.category == "Buff" ? "Effects/Buffs" : "Effects/Debuffs", out bool c), created: c)).ToList();
            foreach (var (d, asset, created) in ensured)
            {
                var so = new SerializedObject(asset);
                Set(so, d.id, "EffectId", d.id);
                Set(so, d.id, "DisplayName", d.displayName);
                SetEnum(so, d.id, "Category", d.category);
                SetEnum(so, d.id, "Stacking", d.stacking);
                Set(so, d.id, "MaxStacks", d.maxStacks);
                Set(so, d.id, "DurationTurns", d.durationTurns);
                Set(so, d.id, "TicksDamage", d.ticksDamage || d.tickDamageAmount > 0 || d.tickPercentMaxHP > 0f);
                Set(so, d.id, "TickDamageAmount", d.tickDamageAmount);
                Set(so, d.id, "TickPercentMaxHP", d.tickPercentMaxHP);
                Set(so, d.id, "EscalatingTick", d.escalatingTick);
                Set(so, d.id, "TickEscalationFactor", d.tickEscalationFactor);
                Set(so, d.id, "HealPerTurn", d.healPerTurn);
                Set(so, d.id, "HealPercentMaxHP", d.healPercentMaxHP);
                Set(so, d.id, "PreventsAction", d.preventsAction);
                Set(so, d.id, "Taunts", d.taunts);
                Set(so, d.id, "BlocksIncomingDamage", d.blocksIncomingDamage);
                Set(so, d.id, "OnlyBlocksEnemyAttacks", d.onlyBlocksEnemyAttacks);
                Set(so, d.id, "OutgoingDamageMultiplier", d.outgoingDamageMultiplier);
                Set(so, d.id, "IncomingDamageMultiplier", d.incomingDamageMultiplier);
                Set(so, d.id, "ReflectPercent", d.reflectPercent);
                Set(so, d.id, "CleansesDebuffsOnApply", d.cleansesDebuffsOnApply);
                Set(so, d.id, "BlocksDebuffs", d.blocksDebuffs);
                Set(so, d.id, "ConsumesBlockingEffect", d.consumesBlockingEffect);
                SetEnum(so, d.id, "BonusDamageElement", d.bonusDamageElement);
                Set(so, d.id, "BonusDamageMultiplier", d.bonusDamageMultiplier);
                SetEnum(so, d.id, "ChanceBoostElement", d.chanceBoostElement);
                Set(so, d.id, "ChanceBoostAmount", d.chanceBoostAmount);
                Set(so, d.id, "SpreadsBonusDamageToSameEffect", d.spreadsBonusDamageToSameEffect);
                Set(so, d.id, "AttackPercentPerStack", d.attackPercentPerStack);
                Set(so, d.id, "DefensePercentPerStack", d.defensePercentPerStack);
                Set(so, d.id, "DefenseReductionPercent", d.defenseReductionPercent);
                Set(so, d.id, "Untargetable", d.untargetable);
                Set(so, d.id, "LifestealPercent", d.lifestealPercent);
                Set(so, d.id, "MaxHPBonusPercent", d.maxHPBonusPercent);
                Set(so, d.id, "ExpiresAfterBattle", d.expiresAfterBattle);

                var blocked = d.blockedByEffectIds ?? new string[0];
                var blockedProp = Prop(so, d.id, "BlockedByEffects");
                if (blockedProp != null)
                {
                    blockedProp.arraySize = blocked.Length;
                    for (int i = 0; i < blocked.Length; i++)
                        blockedProp.GetArrayElementAtIndex(i).objectReferenceValue = registry.Resolve<EffectDataSO>(blocked[i]);
                }

                var rules = d.interactions ?? new EffectInteractionDef[0];
                var rulesProp = Prop(so, d.id, "Interactions");
                if (rulesProp != null)
                {
                    rulesProp.arraySize = rules.Length;
                    for (int i = 0; i < rules.Length; i++)
                    {
                        var el = rulesProp.GetArrayElementAtIndex(i);
                        el.FindPropertyRelative("TargetEffect").objectReferenceValue = registry.Resolve<EffectDataSO>(rules[i].targetEffectId);
                        var type = el.FindPropertyRelative("InteractionType");
                        type.enumValueIndex = Array.IndexOf(type.enumNames, rules[i].interactionType);
                    }
                }
                Finish(asset, so, created);
            }
        }

        void Weapons()
        {
            foreach (var d in db.Weapons)
            {
                var asset = Ensure<WeaponSymbol>(d, "Weapons", out bool created);
                var so = new SerializedObject(asset);
                Set(so, d.id, "DisplayName", d.displayName);
                Set(so, d.id, "BaseDamage", d.baseDamage);
                Set(so, d.id, "BaseHitCount", d.baseHitCount);
                Finish(asset, so, created);
            }
        }

        void Elements()
        {
            foreach (var d in db.Elements)
            {
                var asset = Ensure<ElementSymbol>(d, "Elements", out bool created);
                var so = new SerializedObject(asset);
                Set(so, d.id, "DisplayName", d.displayName);
                SetEnum(so, d.id, "Type", d.elementType);
                SetRef<EffectDataSO>(so, d.id, "AppliedEffect", d.appliedEffectId);
                Set(so, d.id, "AppliedEffectChance", d.appliedEffectChance);
                Set(so, d.id, "AppliesEffectToAttacker", d.appliesEffectToAttacker);
                SetRef<WeaponSymbol>(so, d.id, "BoostedWeapon", d.boostedWeaponId);
                Set(so, d.id, "BoostedWeaponDamageMultiplier", d.boostedWeaponDamageMultiplier);
                Finish(asset, so, created);
            }
        }

        void Modifiers()
        {
            foreach (var d in db.Modifiers)
            {
                var asset = Ensure<ModifierSymbol>(d, "Modifiers", out bool created);
                var so = new SerializedObject(asset);
                Set(so, d.id, "DisplayName", d.displayName);
                Set(so, d.id, "DamageMultiplier", d.damageMultiplier);
                Set(so, d.id, "IsCrit", d.isCrit);
                Set(so, d.id, "CritMultiplier", d.critMultiplier);
                Set(so, d.id, "OverrideDamage", d.overrideDamage);
                Set(so, d.id, "HitCountOverride", d.hitCountOverride);
                Set(so, d.id, "HitDamageMultiplier", d.hitDamageMultiplier);
                Set(so, d.id, "Misses", d.misses);
                Set(so, d.id, "IsConfusion", d.isConfusion);
                Set(so, d.id, "IsHeal", d.isHeal);
                Set(so, d.id, "OneShot", d.oneShot);
                Set(so, d.id, "LifestealPercent", d.lifestealPercent);
                Set(so, d.id, "Spreads", d.spreads);
                Set(so, d.id, "SpreadDamagePercent", d.spreadDamagePercent);
                Set(so, d.id, "SelfDamagePercent", d.selfDamagePercent);
                SetRef<EffectDataSO>(so, d.id, "SelfAppliedEffect", d.selfAppliedEffectId);
                Finish(asset, so, created);
            }
        }

        void Reels()
        {
            foreach (var d in db.Reels)
            {
                if (d.isTemplate) { report.Skipped++; continue; }

                UnityEngine.Object asset;
                bool created;
                string folder = ReelFolder(d);
                switch (d.reelType)
                {
                    case "Weapon": asset = Ensure<WeaponReelConfig>(d, folder, out created); break;
                    case "Element": asset = Ensure<ElementReelConfig>(d, folder, out created); break;
                    default: asset = Ensure<ModifierReelConfig>(d, folder, out created); break;
                }

                var so = new SerializedObject(asset);
                var entries = Prop(so, d.id, "Entries");
                if (entries != null)
                {
                    var effective = db.EffectiveEntries(d);
                    entries.arraySize = effective.Count;
                    for (int i = 0; i < effective.Count; i++)
                    {
                        var el = entries.GetArrayElementAtIndex(i);
                        var symbol = d.reelType == "Weapon" ? (UnityEngine.Object)registry.Resolve<WeaponSymbol>(effective[i].symbolId)
                                   : d.reelType == "Element" ? registry.Resolve<ElementSymbol>(effective[i].symbolId)
                                   : registry.Resolve<ModifierSymbol>(effective[i].symbolId);
                        if (symbol == null) report.Error(d.id, $"Symbol '{effective[i].symbolId}' has not been generated yet. Generate that category first.");
                        el.FindPropertyRelative("Symbol").objectReferenceValue = symbol;
                        el.FindPropertyRelative("Weight").floatValue = effective[i].weight;
                    }
                }
                Finish(asset, so, created);
            }
        }

        void Characters()
        {
            foreach (var d in db.Characters)
            {
                var asset = Ensure<Character>(d, "Characters", out bool created);
                var so = new SerializedObject(asset);
                Set(so, d.id, "CharacterName", d.displayName);
                if (!string.IsNullOrEmpty(d.description)) Set(so, d.id, "Description", d.description);
                Set(so, d.id, "MaxHP", d.maxHP);
                Set(so, d.id, "DamageMultiplier", d.damageMultiplier);
                Set(so, d.id, "HealMultiplier", d.healMultiplier);
                Set(so, d.id, "BaseDefense", d.baseDefense);
                SetRef<WeaponSymbol>(so, d.id, "WeaponLock", d.weaponLockId);
                SetRef<WeaponReelConfig>(so, d.id, "WeaponReelConfig", d.weaponReelId);
                SetRef<ElementReelConfig>(so, d.id, "ElementReelConfig", d.elementReelId);
                SetRef<ModifierReelConfig>(so, d.id, "ModifierReelConfig", d.modifierReelId);

                var role = FindRole(d.role);
                if (role == null) report.Error(d.id, $"No CharacterRoleSO asset found for role '{d.role}'.");
                else Prop(so, d.id, "Role").objectReferenceValue = role;

                WriteAffinities(so, d);
                var passiveIds = d.passiveIds ?? new string[0];
                var passivesProp = Prop(so, d.id, "Passives");
                if (passivesProp != null)
                {
                    passivesProp.arraySize = passiveIds.Length;
                    for (int i = 0; i < passiveIds.Length; i++)
                    {
                        var passive = registry.Resolve<PassiveSO>(passiveIds[i]);
                        if (passive == null) report.Error(d.id, $"Passives: '{passiveIds[i]}' has not been generated yet. Generate Passives first.");
                        passivesProp.GetArrayElementAtIndex(i).objectReferenceValue = passive;
                    }
                }
                Finish(asset, so, created);
            }
            AddToRoster();
        }

        // New characters are appended to the Resources roster so recruitment and unlocks can find them
        void AddToRoster()
        {
            var guid = AssetDatabase.FindAssets("t:CharacterRoster").FirstOrDefault();
            if (guid == null) { report.Warn("roster", "No CharacterRoster asset found; add new characters to it by hand."); return; }

            var roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(AssetDatabase.GUIDToAssetPath(guid));
            var so = new SerializedObject(roster);
            var list = so.FindProperty("Characters");
            var present = new HashSet<UnityEngine.Object>();
            for (int i = 0; i < list.arraySize; i++) present.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);

            foreach (var d in db.Characters)
            {
                var c = registry.Resolve<Character>(d.id);
                if (c == null || present.Contains(c)) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = c;
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(roster);
        }

        // The GDD chart only has x0 / x0.5 / x1 / x2. They map onto the existing
        // Immune / Resistant / Normal / Weak responses
        void WriteAffinities(SerializedObject so, CharacterDef d)
        {
            var entries = (d.damageReceived ?? new AffinityDef[0]).Where(a => a.multiplier != 1f).ToArray();
            var prop = Prop(so, d.id, "ElementalAffinities");
            if (prop == null) return;

            prop.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var el = prop.GetArrayElementAtIndex(i);
                SetEnumRelative(el.FindPropertyRelative("Element"), entries[i].element);
                string response = entries[i].multiplier >= 2f ? "Weak" : entries[i].multiplier > 0f ? "Resistant" : "Immune";
                SetEnumRelative(el.FindPropertyRelative("Response"), response);
            }
            // Legacy single weakness would otherwise be applied when the array is empty
            SetEnum(so, d.id, "ElementalWeakness", "None");
        }

        static void SetEnumRelative(SerializedProperty p, string name) => p.enumValueIndex = Array.IndexOf(p.enumNames, name);

        static CharacterRoleSO FindRole(string role)
        {
            var wanted = role == "DPS" ? CharacterRole.DamageDealer : (CharacterRole)Enum.Parse(typeof(CharacterRole), role);
            return AssetDatabase.FindAssets("t:CharacterRoleSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<CharacterRoleSO>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(r => r != null && r.Role == wanted);
        }

        // Every passive asset is created first so random-pool references can point at any of them
        void Passives()
        {
            var created = db.Passives.ToDictionary(d => d.id, d =>
            {
                var a = Ensure<PassiveSO>(d, "Passives", out bool c);
                return (asset: a, created: c);
            });

            foreach (var d in db.Passives)
            {
                var fx = d.effects ?? new PassiveEffectDef[0];
                var effectAssets = new PassiveEffect[fx.Length];
                for (int i = 0; i < fx.Length; i++)
                {
                    // Each passive effect is its own asset, owned under the id "<passive id>#<index>"
                    var fxDef = new DefBase { id = $"{d.id}#{i}", displayName = d.displayName };
                    var fxAsset = Ensure<PassiveEffect>(fxDef, "Passives/Effects", out bool fxCreated);
                    var fxSo = new SerializedObject(fxAsset);
                    Set(fxSo, fxDef.id, "Description", d.displayName);
                    SetEnum(fxSo, fxDef.id, "Type", fx[i].type);
                    SetRef<EffectDataSO>(fxSo, fxDef.id, "EffectData", fx[i].effectId);
                    Set(fxSo, fxDef.id, "DurationOverride", fx[i].durationOverride);
                    Set(fxSo, fxDef.id, "HealAmount", fx[i].healAmount);
                    Set(fxSo, fxDef.id, "HealPercentMaxHP", fx[i].healPercentMaxHP);
                    Set(fxSo, fxDef.id, "PercentDamageBonus", fx[i].percentDamageBonus);
                    Set(fxSo, fxDef.id, "GoldGainPercent", fx[i].goldGainPercent);
                    if (fx[i].reviveRounds > 0) Set(fxSo, fxDef.id, "ReviveRounds", fx[i].reviveRounds);
                    if (fx[i].formRounds > 0) Set(fxSo, fxDef.id, "FormRounds", fx[i].formRounds);
                    if (fx[i].formHPMultiplier > 0f) Set(fxSo, fxDef.id, "FormHPMultiplier", fx[i].formHPMultiplier);

                    var formIds = fx[i].formEffectIds ?? new string[0];
                    var formProp = Prop(fxSo, fxDef.id, "FormEffects");
                    if (formProp != null)
                    {
                        formProp.arraySize = formIds.Length;
                        for (int j = 0; j < formIds.Length; j++)
                            SetRef<EffectDataSO>(fxSo, fxDef.id, $"FormEffects.Array.data[{j}]", formIds[j]);
                    }

                    var table = fx[i].elementTable ?? new ElementEffectDef[0];
                    var tableProp = Prop(fxSo, fxDef.id, "ElementTable");
                    if (tableProp != null)
                    {
                        tableProp.arraySize = table.Length;
                        for (int j = 0; j < table.Length; j++)
                        {
                            string path = $"ElementTable.Array.data[{j}]";
                            SetEnum(fxSo, fxDef.id, path + ".Element", table[j].element);
                            SetRef<EffectDataSO>(fxSo, fxDef.id, path + ".Buff", table[j].buffEffectId);
                            Set(fxSo, fxDef.id, path + ".BuffDuration", table[j].buffDuration);
                            SetRef<EffectDataSO>(fxSo, fxDef.id, path + ".Debuff", table[j].debuffEffectId);
                            Set(fxSo, fxDef.id, path + ".DebuffDuration", table[j].debuffDuration);
                        }
                    }

                    var pool = fx[i].randomPoolPassiveIds ?? new string[0];
                    var poolProp = Prop(fxSo, fxDef.id, "RandomPool");
                    if (poolProp != null)
                    {
                        poolProp.arraySize = pool.Length;
                        for (int j = 0; j < pool.Length; j++)
                            poolProp.GetArrayElementAtIndex(j).objectReferenceValue = created[pool[j]].asset;
                    }
                    Finish(fxAsset, fxSo, fxCreated);
                    effectAssets[i] = fxAsset;
                }

                var (asset, wasCreated) = created[d.id];
                var so = new SerializedObject(asset);
                Set(so, d.id, "PassiveName", d.displayName);
                Set(so, d.id, "Description", d.description);
                SetEnum(so, d.id, "Trigger", d.trigger);
                SetEnum(so, d.id, "RequiredElement", d.requiredElement);
                var list = Prop(so, d.id, "Effects");
                if (list != null)
                {
                    list.arraySize = effectAssets.Length;
                    for (int i = 0; i < effectAssets.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = effectAssets[i];
                }
                Finish(asset, so, wasCreated);
            }
        }

        // Item effects are inline data on the item, so only the item asset is generated
        void Items()
        {
            foreach (var d in db.Items)
            {
                var asset = Ensure<UniqueItemSO>(d, $"Items/{d.rarity}", out bool created);
                var so = new SerializedObject(asset);
                Set(so, d.id, "ItemName", d.displayName);
                Set(so, d.id, "Description", d.description);
                Set(so, d.id, "EffectDescription", d.effectDescription);
                Set(so, d.id, "ConditionText", d.conditionText);
                SetEnum(so, d.id, "Rarity", d.rarity);
                Set(so, d.id, "MaxStack", d.maxStack);
                Set(so, d.id, "Togglable", d.togglable);
                var fx = d.effects ?? new ItemEffectDef[0];
                var list = Prop(so, d.id, "Effects");
                if (list != null)
                {
                    list.arraySize = fx.Length;
                    for (int i = 0; i < fx.Length; i++)
                    {
                        var e = list.GetArrayElementAtIndex(i);
                        SetEnumRelative(e.FindPropertyRelative("Type"), fx[i].type);
                        e.FindPropertyRelative("Value").floatValue = fx[i].value;
                        e.FindPropertyRelative("Value2").floatValue = fx[i].value2;
                        e.FindPropertyRelative("Value3").floatValue = fx[i].value3;
                        e.FindPropertyRelative("Chance").floatValue = fx[i].chance;
                        e.FindPropertyRelative("Duration").intValue = fx[i].duration;
                        e.FindPropertyRelative("Effect").objectReferenceValue = string.IsNullOrEmpty(fx[i].effectId) ? null : registry.Resolve<EffectDataSO>(fx[i].effectId);
                        e.FindPropertyRelative("Modifier").objectReferenceValue = string.IsNullOrEmpty(fx[i].modifierId) ? null : registry.Resolve<ModifierSymbol>(fx[i].modifierId);
                        SetEnumRelative(e.FindPropertyRelative("Element"), string.IsNullOrEmpty(fx[i].element) ? "None" : fx[i].element);
                        e.FindPropertyRelative("EnemyTypeName").stringValue = fx[i].enemyTypeName ?? "";
                    }
                }
                Finish(asset, so, created);
            }
        }

        void Synergies()
        {
            foreach (var d in db.Synergies)
            {
                var fx = d.effects ?? new SynergyEffectDef[0];
                var effectAssets = new SynergyEffect[fx.Length];
                for (int i = 0; i < fx.Length; i++)
                {
                    // Each synergy effect is its own asset, owned under the id "<synergy id>#<index>"
                    var fxDef = new DefBase { id = $"{d.id}#{i}", displayName = d.displayName };
                    var fxAsset = Ensure<SynergyEffect>(fxDef, "Synergies/Effects", out bool fxCreated);
                    var fxSo = new SerializedObject(fxAsset);
                    Set(fxSo, fxDef.id, "Description", d.displayName);
                    SetEnum(fxSo, fxDef.id, "Type", fx[i].type);
                    Set(fxSo, fxDef.id, "FlatDamageBonus", fx[i].flatDamageBonus);
                    Set(fxSo, fxDef.id, "PercentDamageBonus", fx[i].percentDamageBonus);
                    Set(fxSo, fxDef.id, "AdditionalHits", fx[i].additionalHits);
                    SetRef<EffectDataSO>(fxSo, fxDef.id, "EffectData", fx[i].effectId);
                    Set(fxSo, fxDef.id, "DurationOverride", fx[i].durationOverride);
                    Set(fxSo, fxDef.id, "HealAmount", fx[i].healAmount);
                    Set(fxSo, fxDef.id, "PercentMaxHP", fx[i].percentMaxHP);
                    SetRef<ModifierSymbol>(fxSo, fxDef.id, "ModifierData", fx[i].modifierId);
                    Set(fxSo, fxDef.id, "Stacks", fx[i].stacks);
                    Set(fxSo, fxDef.id, "Amount", fx[i].amount);
                    Set(fxSo, fxDef.id, "AffectsAllEnemies", fx[i].affectsAllEnemies);
                    Finish(fxAsset, fxSo, fxCreated);
                    effectAssets[i] = fxAsset;
                }

                var asset = Ensure<WeaponSynergy>(d, "Synergies", out bool created);
                var so = new SerializedObject(asset);
                Set(so, d.id, "SynergyName", d.displayName);
                SetRef<WeaponSymbol>(so, d.id, "RequiredWeapon", d.weaponId);
                SetRef<ElementSymbol>(so, d.id, "RequiredElement", d.elementId);
                SetRef<ModifierSymbol>(so, d.id, "RequiredModifier", d.modifierId);
                var list = Prop(so, d.id, "Effects");
                if (list != null)
                {
                    list.arraySize = effectAssets.Length;
                    for (int i = 0; i < effectAssets.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = effectAssets[i];
                }
                Finish(asset, so, created);
            }
        }
    }
}
