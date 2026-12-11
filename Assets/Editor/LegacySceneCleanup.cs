using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GalacticFrontier.EditorTools
{
    /// <summary>
    /// Editor-only, opt-in cleanup for the legacy scene-bound components from the P1 deletion audit
    /// (approved by Yi: 10 in MainScene, SlimeController in HomeScene). Type names are strings so the
    /// tool still compiles after the old scripts are deleted.
    /// Safety: a component that any other object in the scene references is KEPT and reported; a scene
    /// is saved only if the missing-script / missing-reference counts do not rise above the baseline
    /// taken before removal; an already-open scene with unsaved changes is skipped. Prefabs are not touched.
    /// </summary>
    public static class LegacySceneCleanup
    {
        private const string MainScene = "Assets/Resources/Scenes/MainScene.unity";
        private const string HomeScene = "Assets/Resources/Scenes/HomeScene.unity";

        private static readonly string[] MainTypes =
        {
            "CrosshairAnimator", "HoverShowEditButton", "LunaController", "SpellController",
            "DebugPanelController", "AchievementController", "VideoPlayerController",
            "GalaxyGenerator", "SettingsManager", "CardDrawingManager"
        };

        private static readonly string[] HomeTypes = { "SlimeController" };

        [MenuItem("Galactic Frontier/Legacy Cleanup/Dry Run (report only)")]
        private static void DryRunMenu() => Debug.Log(RunCli("dry"));

        [MenuItem("Galactic Frontier/Legacy Cleanup/Apply (Yi only)")]
        private static void ApplyMenu()
        {
            if (!EditorUtility.DisplayDialog("Legacy Scene Cleanup",
                    "Remove the audited legacy components from MainScene and HomeScene?", "Apply", "Cancel"))
                return;
            Debug.Log(RunCli("apply"));
        }

        /// <summary>CLI entry: mode = "dry" or "apply". Returns a plain-text report.</summary>
        public static string RunCli(string mode)
        {
            var apply = string.Equals(mode, "apply", StringComparison.OrdinalIgnoreCase);
            var sb = new StringBuilder();
            sb.AppendLine($"[LegacyCleanup] {(apply ? "APPLY" : "DRY RUN")}");
            ProcessScene(MainScene, MainTypes, apply, sb);
            ProcessScene(HomeScene, HomeTypes, apply, sb);
            return sb.ToString();
        }

        private static void ProcessScene(string path, string[] typeNames, bool apply, StringBuilder sb)
        {
            if (!File.Exists(path)) { sb.AppendLine($"SCENE {path}: missing file"); return; }

            var scene = SceneManager.GetSceneByPath(path);
            var alreadyLoaded = scene.IsValid() && scene.isLoaded;
            if (alreadyLoaded && scene.isDirty && apply)
            {
                sb.AppendLine($"SCENE {path}: SKIPPED (open in editor with unsaved changes)");
                return;
            }
            if (!alreadyLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            if (!scene.IsValid() || !scene.isLoaded) { sb.AppendLine($"SCENE {path}: could not open"); return; }

            try
            {
                var baseline = Scan(scene, null);
                sb.AppendLine($"SCENE {path}: baseline missingScripts={baseline.MissingScripts} missingRefs={baseline.MissingReferences}");

                var all = new List<GameObject>();
                foreach (var root in scene.GetRootGameObjects()) all.AddRange(AllGameObjects(root));

                var toRemove = new List<Component>();
                var emptyAfter = new List<GameObject>();
                foreach (var typeName in typeNames)
                {
                    var found = 0;
                    foreach (var go in all)
                    {
                        foreach (var c in MatchingComponents(go, typeName))
                        {
                            found++;
                            var refs = FindReferencesTo(all, c);
                            var prefabInst = PrefabUtility.IsPartOfPrefabInstance(c);
                            if (refs.Count > 0)
                            {
                                sb.AppendLine($"  KEEP   {typeName} @ {GetPath(go)} — referenced by: {string.Join("; ", refs)}");
                                continue;
                            }
                            if (prefabInst && !PrefabUtility.IsAddedComponentOverride(c))
                            {
                                sb.AppendLine($"  KEEP   {typeName} @ {GetPath(go)} — comes from a prefab asset (not touching prefabs)");
                                continue;
                            }
                            toRemove.Add(c);
                            sb.AppendLine($"  {(apply ? "REMOVE" : "WOULD REMOVE")} {typeName} @ {GetPath(go)}");
                        }
                    }
                    if (found == 0) sb.AppendLine($"  NOT FOUND {typeName}");
                }

                foreach (var c in toRemove)
                {
                    var go = c.gameObject;
                    if (IsEmptyAfter(go, toRemove) && FindReferencesTo(all, go).Count == 0
                        && !PrefabUtility.IsPartOfPrefabInstance(go) && !emptyAfter.Contains(go))
                    {
                        emptyAfter.Add(go);
                        sb.AppendLine($"  {(apply ? "DELETE NODE" : "WOULD DELETE NODE")} {GetPath(go)} (empty after removal, unreferenced)");
                    }
                }

                if (!apply) return;

                var undoGroup = Undo.GetCurrentGroup();
                foreach (var c in toRemove) if (c != null) Undo.DestroyObjectImmediate(c);
                foreach (var go in emptyAfter) if (go != null) Undo.DestroyObjectImmediate(go);

                var after = Scan(scene, sb);
                sb.AppendLine($"SCENE {path}: after missingScripts={after.MissingScripts} missingRefs={after.MissingReferences}");
                if (after.MissingScripts <= baseline.MissingScripts && after.MissingReferences <= baseline.MissingReferences)
                {
                    if (toRemove.Count > 0) EditorSceneManager.SaveScene(scene);
                    sb.AppendLine($"SCENE {path}: VALIDATION CLEAN (no new missing scripts/refs); saved={toRemove.Count > 0}");
                }
                else
                {
                    sb.AppendLine($"SCENE {path}: VALIDATION FAILED; NOT saved; reverting");
                    Undo.RevertAllDownToGroup(undoGroup);
                }
            }
            finally
            {
                if (!alreadyLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static List<string> FindReferencesTo(List<GameObject> all, UnityEngine.Object target)
        {
            var hits = new List<string>();
            var targetGo = target as GameObject;
            foreach (var go in all)
            {
                foreach (var comp in go.GetComponents<Component>())
                {
                    if (comp == null || comp == target) continue;
                    if (targetGo == null && comp.gameObject == ((Component)target).gameObject && comp is Transform) continue;
                    if (targetGo != null && comp.gameObject == targetGo) continue;
                    var so = new SerializedObject(comp);
                    var it = so.GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == target)
                        {
                            hits.Add($"{GetPath(go)}:{comp.GetType().Name}.{it.propertyPath}");
                            break;
                        }
                    }
                }
            }
            return hits;
        }

        private static bool IsEmptyAfter(GameObject go, List<Component> removing)
        {
            if (go.transform.childCount > 0) return false;
            foreach (var c in go.GetComponents<Component>())
            {
                if (c == null) return false;
                if (c is Transform || removing.Contains(c)) continue;
                return false;
            }
            return true;
        }

        private sealed class Report { public int MissingScripts; public int MissingReferences; }

        private static Report Scan(Scene scene, StringBuilder sb)
        {
            var r = new Report();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var go in AllGameObjects(root))
            {
                var ms = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
                if (ms > 0) { r.MissingScripts += ms; sb?.AppendLine($"    missing script x{ms} @ {GetPath(go)}"); }
                foreach (var comp in go.GetComponents<Component>())
                {
                    if (comp == null) continue;
                    var it = new SerializedObject(comp).GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType == SerializedPropertyType.ObjectReference
                            && it.objectReferenceValue == null && it.objectReferenceInstanceIDValue != 0)
                        {
                            r.MissingReferences++;
                            sb?.AppendLine($"    missing ref @ {GetPath(go)}:{comp.GetType().Name}.{it.propertyPath}");
                        }
                    }
                }
            }
            return r;
        }

        private static IEnumerable<GameObject> AllGameObjects(GameObject root)
        {
            if (root == null) yield break;
            yield return root;
            for (var i = 0; i < root.transform.childCount; i++)
                foreach (var child in AllGameObjects(root.transform.GetChild(i).gameObject))
                    yield return child;
        }

        private static Component[] MatchingComponents(GameObject go, string typeName)
        {
            var list = new List<Component>();
            foreach (var c in go.GetComponents<Component>())
                if (c != null && c.GetType().Name == typeName) list.Add(c);
            return list.ToArray();
        }

        private static string GetPath(GameObject go)
        {
            var parts = new List<string>();
            for (var t = go.transform; t != null; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
