using UnityEditor;
using UnityEngine;

namespace CasinoDungeon.ContentFactory
{
    public class ContentFactoryWindow : EditorWindow
    {
        ContentReport lastReport;
        string lastAction = "";
        Vector2 scroll;

        [MenuItem("Tools/Casino Dungeon/Content Factory")]
        static void Open() => GetWindow<ContentFactoryWindow>("Content Factory");

        void OnGUI()
        {
            EditorGUILayout.HelpBox($"Definitions: {ContentDatabase.DefinitionsFolder}\nGenerated assets: {ContentRegistry.GeneratedRoot}", MessageType.None);

            EditorGUILayout.LabelField("All categories", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Validate")) Validate();
                if (GUILayout.Button("Generate / Update")) Generate(ContentCategory.All);
                if (GUILayout.Button("Full Rebuild")) FullRebuild();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Generate a single category", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (ContentCategory c in new[] { ContentCategory.Effects, ContentCategory.Weapons, ContentCategory.Elements, ContentCategory.Modifiers })
                    if (GUILayout.Button(c.ToString())) Generate(c);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (ContentCategory c in new[] { ContentCategory.Reels, ContentCategory.Passives, ContentCategory.Characters, ContentCategory.Synergies })
                    if (GUILayout.Button(c.ToString())) Generate(c);
                                if (GUILayout.Button("Items")) Generate(ContentCategory.Items);
            }

            EditorGUILayout.Space();
            DrawReport();
        }

        void Validate()
        {
            lastReport = ContentValidator.Validate(ContentDatabase.Load());
            lastAction = "Validate (no assets changed)";
        }

        void Generate(ContentCategory categories)
        {
            lastReport = ContentGenerator.Run(ContentDatabase.Load(), ContentRegistry.LoadOrCreate(), categories);
            lastAction = $"Generate / Update: {categories}";
        }

        void FullRebuild()
        {
            var db = ContentDatabase.Load();
            var validation = ContentValidator.Validate(db);
            if (validation.HasErrors)
            {
                lastReport = validation;
                lastAction = "Full Rebuild cancelled: definitions have errors";
                return;
            }

            if (!EditorUtility.DisplayDialog("Full Rebuild",
                "This deletes every asset the Content Factory created (under " + ContentRegistry.GeneratedRoot + ") and regenerates everything.\n\n" +
                "Assets that existed before the factory, and any other assets, are never deleted. " +
                "Anything referencing a deleted generated asset will lose that reference until it is reassigned.\n\nContinue?",
                "Delete and rebuild", "Cancel"))
                return;

            var registry = ContentRegistry.LoadOrCreate();
            int deleted = ContentGenerator.DeleteGenerated(registry);
            lastReport = ContentGenerator.Run(db, registry, ContentCategory.All);
            lastAction = $"Full Rebuild ({deleted} generated assets deleted)";
        }

        void DrawReport()
        {
            if (lastReport == null) return;

            EditorGUILayout.LabelField(lastAction, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Created {lastReport.Created}   Updated {lastReport.Updated}   Unchanged {lastReport.Unchanged}   Skipped {lastReport.Skipped}");
            EditorGUILayout.LabelField($"Errors {lastReport.Errors.Count}   Warnings {lastReport.Warnings.Count}");

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var e in lastReport.Errors) EditorGUILayout.HelpBox(e, MessageType.Error);
            foreach (var w in lastReport.Warnings) EditorGUILayout.HelpBox(w, MessageType.Warning);
            if (!lastReport.HasErrors && lastReport.Warnings.Count == 0)
                EditorGUILayout.HelpBox("No problems found.", MessageType.Info);
            EditorGUILayout.EndScrollView();
        }
    }
}
