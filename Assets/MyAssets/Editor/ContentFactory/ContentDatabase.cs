using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CasinoDungeon.ContentFactory
{
    // Reads every JSON definition file into one in-memory set. Never touches assets.
    public class ContentDatabase
    {
        public const string DefinitionsFolder = "Assets/MyAssets/ContentDefinitions";

        public WeaponDef[] Weapons = new WeaponDef[0];
        public ElementDef[] Elements = new ElementDef[0];
        public ModifierDef[] Modifiers = new ModifierDef[0];
        public EffectDef[] Effects = new EffectDef[0];
        public ReelDef[] Reels = new ReelDef[0];
        public CharacterDef[] Characters = new CharacterDef[0];
        public SynergyDef[] Synergies = new SynergyDef[0];
        public PassiveDef[] Passives = new PassiveDef[0];
        public StubDef[] Enemies = new StubDef[0];
        public ItemDef[] Items = new ItemDef[0];
        public StubDef[] Rooms = new StubDef[0];
        public StubDef[] Floors = new StubDef[0];

        // Parse failures and missing files, the validator reports these as errors
        public readonly List<string> LoadErrors = new List<string>();

        public static ContentDatabase Load()
        {
            var db = new ContentDatabase();
            db.Weapons = db.Read<WeaponFile>("weapons.json")?.weapons ?? db.Weapons;
            db.Elements = db.Read<ElementFile>("elements.json")?.elements ?? db.Elements;
            db.Modifiers = db.Read<ModifierFile>("modifiers.json")?.modifiers ?? db.Modifiers;
            db.Effects = db.Read<EffectFile>("effects.json")?.effects ?? db.Effects;
            db.Reels = db.Read<ReelFile>("reels.json")?.reels ?? db.Reels;
            db.Characters = db.Read<CharacterFile>("characters.json")?.characters ?? db.Characters;
            db.Synergies = db.Read<SynergyFile>("synergies.json")?.synergies ?? db.Synergies;
            db.Passives = db.Read<PassiveFile>("passives.json")?.passives ?? db.Passives;
            db.Enemies = db.Read<StubFile>("enemies.json")?.items ?? db.Enemies;
            db.Items = db.Read<ItemFile>("items.json")?.items ?? db.Items;
            db.Rooms = db.Read<StubFile>("rooms.json")?.items ?? db.Rooms;
            db.Floors = db.Read<StubFile>("floors.json")?.items ?? db.Floors;
            return db;
        }

        private T Read<T>(string fileName) where T : class
        {
            string path = Path.Combine(DefinitionsFolder, fileName);
            if (!File.Exists(path))
            {
                LoadErrors.Add($"Missing definition file: {path}");
                return null;
            }

            try
            {
                return JsonUtility.FromJson<T>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                LoadErrors.Add($"Could not parse {fileName}: {e.Message}");
                return null;
            }
        }

        // A reel's entries after applying its base reel (one level only)
        public List<ReelEntryDef> EffectiveEntries(ReelDef reel)
        {
            var result = new List<ReelEntryDef>();
            var baseReel = string.IsNullOrEmpty(reel.baseReelId) ? null : Array.Find(Reels, r => r.id == reel.baseReelId);
            if (baseReel?.entries != null)
                foreach (var e in baseReel.entries) result.Add(new ReelEntryDef { symbolId = e.symbolId, weight = e.weight });

            foreach (var e in reel.entries ?? new ReelEntryDef[0])
            {
                var existing = result.Find(x => x.symbolId == e.symbolId);
                if (existing != null) existing.weight = e.weight;
                else result.Add(new ReelEntryDef { symbolId = e.symbolId, weight = e.weight });
            }

            // Character reels list every symbol of the type (missing ones at weight 0), so reward weight changes can always apply
            if (!reel.isTemplate)
            {
                var template = Array.Find(Reels, r => r.isTemplate && r.reelType == reel.reelType && r.entries != null);
                if (template != null)
                    foreach (var e in template.entries)
                        if (!result.Exists(x => x.symbolId == e.symbolId))
                            result.Add(new ReelEntryDef { symbolId = e.symbolId, weight = 0f });
            }
            return result;
        }

        // Every definition across all categories, for duplicate-ID checks
        public IEnumerable<DefBase> AllDefinitions()
        {
            foreach (var d in Weapons) yield return d;
            foreach (var d in Elements) yield return d;
            foreach (var d in Modifiers) yield return d;
            foreach (var d in Effects) yield return d;
            foreach (var d in Reels) yield return d;
            foreach (var d in Characters) yield return d;
            foreach (var d in Synergies) yield return d;
            foreach (var d in Passives) yield return d;
            foreach (var d in Enemies) yield return d;
            foreach (var d in Items) yield return d;
            foreach (var d in Rooms) yield return d;
            foreach (var d in Floors) yield return d;
        }
    }
}
