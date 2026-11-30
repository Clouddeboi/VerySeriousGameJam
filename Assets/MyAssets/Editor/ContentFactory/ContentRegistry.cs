using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CasinoDungeon.ContentFactory
{
    // Tracks which assets the Content Factory owns (stable id -> asset GUID).
    // Only registered assets are ever updated or deleted by the factory.
    public class ContentRegistry : ScriptableObject
    {
        public const string RegistryPath = "Assets/MyAssets/ContentDefinitions/ContentRegistry.asset";
        const string SearchRoot = "Assets/MyAssets/SO";
        public const string GeneratedRoot = "Assets/MyAssets/SO/Generated";

        [Serializable]
        public class Entry
        {
            public string id;
            public string guid;
            // Adopted = existed before the factory; never deleted by Full Rebuild
            public bool adopted;
        }

        public List<Entry> Entries = new List<Entry>();

        public static ContentRegistry LoadOrCreate()
        {
            var registry = AssetDatabase.LoadAssetAtPath<ContentRegistry>(RegistryPath);
            if (registry != null) return registry;

            Directory.CreateDirectory(Path.GetDirectoryName(RegistryPath));
            registry = CreateInstance<ContentRegistry>();
            AssetDatabase.CreateAsset(registry, RegistryPath);
            return registry;
        }

        public Entry Find(string id) => Entries.Find(e => e.id == id);

        public bool IsOwnedPath(string path)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            return Entries.Exists(e => e.guid == guid);
        }

        // Returns null if the id is unregistered or its asset was deleted
        public T Resolve<T>(string id) where T : UnityEngine.Object
        {
            var entry = Find(id);
            if (entry == null) return null;
            string path = AssetDatabase.GUIDToAssetPath(entry.guid);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
        }

        public void Register(string id, UnityEngine.Object asset, bool adopted)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
            var entry = Find(id);
            if (entry == null) Entries.Add(entry = new Entry { id = id });
            entry.guid = guid;
            entry.adopted = adopted;
            EditorUtility.SetDirty(this);
        }

        public void Unregister(string id)
        {
            if (Entries.RemoveAll(e => e.id == id) > 0) EditorUtility.SetDirty(this);
        }

        // Finds an existing asset by exact name that no other id already owns.
        // Returns null when there is no match or more than one (ambiguous).
        public T FindExistingByName<T>(string assetName, out string problem) where T : UnityEngine.Object
        {
            problem = null;
            if (string.IsNullOrEmpty(assetName)) return null;

            var matches = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets($"{assetName} t:{typeof(T).Name}", new[] { SearchRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != assetName) continue;
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) matches.Add(asset);
            }

            if (matches.Count > 1) { problem = $"{matches.Count} assets named '{assetName}'; cannot adopt."; return null; }
            if (matches.Count == 0)
            {
                // Same name exists but not as T: usually the script file name differs from the class name
                foreach (string guid in AssetDatabase.FindAssets(assetName, new[] { SearchRoot }))
                    if (Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)) == assetName)
                        problem = $"'{assetName}' exists but cannot be loaded as {typeof(T).Name}; check that its script file is named {typeof(T).Name}.cs. A new asset will be created instead.";
                return null;
            }

            string matchGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(matches[0]));
            var owner = Entries.Find(e => e.guid == matchGuid);
            if (owner != null) { problem = $"'{assetName}' is already owned by '{owner.id}'."; return null; }
            return matches[0];
        }
    }
}
