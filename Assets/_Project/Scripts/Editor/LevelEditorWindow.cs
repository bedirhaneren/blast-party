using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Game.Gameplay;

namespace Game.Editor
{
    public class LevelEditorWindow : EditorWindow
    {
        LevelDataSO targetLevel;

        [MenuItem("BlastParty/Level Editor")]
        static void Open()
        {
            GetWindow<LevelEditorWindow>("Level Editor");
        }

        void OnGUI()
        {
            targetLevel = (LevelDataSO)EditorGUILayout.ObjectField("Level Data", targetLevel, typeof(LevelDataSO), false);

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(targetLevel == null))
            {
                if (GUILayout.Button("Bake From Scene"))
                    BakeFromScene();

                if (GUILayout.Button("Load Into Scene"))
                    LoadIntoScene();
            }

            if (targetLevel != null)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Placements", targetLevel.targetPlacements.Count.ToString());
            }
        }

        void BakeFromScene()
        {
            var targets = Object.FindObjectsByType<TargetBase>(FindObjectsSortMode.None);
            var placements = new List<TargetPlacementData>();

            foreach (var target in targets)
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(target.gameObject);
                if (source == null)
                {
                    Debug.LogWarning($"Skipping '{target.name}' - not a prefab instance, cannot bake.");
                    continue;
                }

                placements.Add(new TargetPlacementData
                {
                    targetPrefab = source,
                    position = target.transform.position
                });
            }

            Undo.RecordObject(targetLevel, "Bake Level From Scene");
            targetLevel.targetPlacements = placements;
            EditorUtility.SetDirty(targetLevel);
            AssetDatabase.SaveAssets();

            Debug.Log($"Baked {placements.Count} target placement(s) into '{targetLevel.name}'.");
        }

        void LoadIntoScene()
        {
            var existing = Object.FindObjectsByType<TargetBase>(FindObjectsSortMode.None);
            foreach (var t in existing)
                Undo.DestroyObjectImmediate(t.gameObject);

            foreach (var placement in targetLevel.targetPlacements)
            {
                if (placement.targetPrefab == null) continue;

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(placement.targetPrefab);
                instance.transform.position = placement.position;
                Undo.RegisterCreatedObjectUndo(instance, "Load Level Into Scene");
            }

            Debug.Log($"Loaded {targetLevel.targetPlacements.Count} target placement(s) into scene.");
        }
    }
}
