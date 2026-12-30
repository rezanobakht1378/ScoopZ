#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class WinShowClipSetup
    {
        private sealed class ImportHook : AssetPostprocessor
        {
            private static void OnPostprocessAllAssets(
                string[] importedAssets,
                string[] deletedAssets,
                string[] movedAssets,
                string[] movedFromAssetPaths)
            {
                for (int i = 0; i < importedAssets.Length; i++)
                {
                    if (importedAssets[i] == Victory2FbxPath ||
                        importedAssets[i] == Victory3FbxPath ||
                        importedAssets[i] == Defeat2SourcePath ||
                        importedAssets[i] == Defeat3FbxPath)
                    {
                        EditorApplication.delayCall += Setup;
                        return;
                    }
                }
            }
        }

        private const string Victory2FbxPath =
            "Assets/ART/Models/Victory 2.fbx";
        private const string Victory3FbxPath =
            "Assets/ART/Models/Victory 3.fbx";
        private const string Defeat2SourcePath =
            "Assets/ART/Animations/Defeat 2.anim";
        private const string Defeat3FbxPath =
            "Assets/ART/Models/Defeat 3.fbx";
        private const string VictoryClipPath =
            "Assets/ART/Animations/VictoryWinShow.anim";
        private const string DefeatClipPath =
            "Assets/ART/Animations/DefeatWinShow.anim";
        private const string Victory2ClipPath =
            "Assets/ART/Animations/Victory2WinShow.anim";
        private const string Victory3ClipPath =
            "Assets/ART/Animations/Victory3WinShow.anim";
        private const string Defeat2ClipPath =
            "Assets/ART/Animations/Defeat2WinShow.anim";
        private const string Defeat3ClipPath =
            "Assets/ART/Animations/Defeat3WinShow.anim";
        private const string VictoryControllerPath =
            "Assets/ART/Animations/WinShowVictory.controller";
        private const string DefeatControllerPath =
            "Assets/ART/Animations/WinShowDefeat.controller";

        static WinShowClipSetup()
        {
            EditorApplication.delayCall += Setup;
        }

        [MenuItem("ScoopZ/Setup Win Show Clips")]
        public static void Setup()
        {
            bool changed = false;
            changed |= EnsureRemappedClip(
                Defeat2SourcePath,
                Defeat2ClipPath,
                "Defeat2WinShow");
            changed |= EnsureRemappedClipFromModel(
                Victory2FbxPath,
                Victory2ClipPath,
                "Victory 2");
            changed |= EnsureRemappedClipFromModel(
                Victory3FbxPath,
                Victory3ClipPath,
                "Victory 3");
            changed |= EnsureRemappedClipFromModel(
                Defeat3FbxPath,
                Defeat3ClipPath,
                "Defeat3WinShow");
            changed |= EnsureController(
                VictoryControllerPath,
                new[]
                {
                    new ClipState("Victory", VictoryClipPath),
                    new ClipState("Victory 2", Victory2ClipPath),
                    new ClipState("Victory 3", Victory3ClipPath)
                });
            changed |= EnsureController(
                DefeatControllerPath,
                new[]
                {
                    new ClipState("Defeat", DefeatClipPath),
                    new ClipState("Defeat 2", Defeat2ClipPath),
                    new ClipState("Defeat 3", Defeat3ClipPath)
                });

            if (changed)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("Win show clips are ready.");
            }
        }

        private static bool EnsureRemappedClipFromModel(
            string modelPath,
            string destPath,
            string clipName)
        {
            AnimationClip source = LoadModelClip(modelPath);
            if (source == null)
            {
                return false;
            }

            return WriteRemappedClip(source, destPath, clipName);
        }

        private static bool EnsureRemappedClip(
            string sourcePath,
            string destPath,
            string clipName)
        {
            AnimationClip source =
                AssetDatabase.LoadAssetAtPath<AnimationClip>(sourcePath);
            if (source == null)
            {
                return false;
            }

            AnimationClip existing =
                AssetDatabase.LoadAssetAtPath<AnimationClip>(destPath);
            if (existing != null && ClipLooksReady(existing))
            {
                return false;
            }

            return WriteRemappedClip(source, destPath, clipName);
        }

        private static bool WriteRemappedClip(
            AnimationClip source,
            string destPath,
            string clipName)
        {
            AnimationClip dest =
                AssetDatabase.LoadAssetAtPath<AnimationClip>(destPath);
            bool created = dest == null;
            if (created)
            {
                dest = new AnimationClip();
                AssetDatabase.CreateAsset(dest, destPath);
            }
            else if (ClipLooksReady(dest))
            {
                return false;
            }

            dest.ClearCurves();
            dest.name = clipName;
            dest.frameRate = source.frameRate;
            dest.legacy = false;

            EditorCurveBinding[] bindings =
                AnimationUtility.GetCurveBindings(source);
            for (int i = 0; i < bindings.Length; i++)
            {
                EditorCurveBinding binding = bindings[i];
                if (IsRootRotationBinding(binding))
                {
                    continue;
                }

                AnimationCurve curve =
                    AnimationUtility.GetEditorCurve(source, binding);
                binding.path = RemapPath(binding.path);
                AnimationUtility.SetEditorCurve(dest, binding, curve);
            }

            EditorCurveBinding[] objectBindings =
                AnimationUtility.GetObjectReferenceCurveBindings(source);
            for (int i = 0; i < objectBindings.Length; i++)
            {
                EditorCurveBinding binding = objectBindings[i];
                ObjectReferenceKeyframe[] keys =
                    AnimationUtility.GetObjectReferenceCurve(
                        source,
                        binding);
                binding.path = RemapPath(binding.path);
                AnimationUtility.SetObjectReferenceCurve(
                    dest,
                    binding,
                    keys);
            }

            AnimationClipSettings settings =
                AnimationUtility.GetAnimationClipSettings(dest);
            settings.loopTime = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            AnimationUtility.SetAnimationClipSettings(dest, settings);
            EditorUtility.SetDirty(dest);
            return true;
        }

        private static bool ClipLooksReady(AnimationClip clip)
        {
            if (clip == null)
            {
                return false;
            }

            EditorCurveBinding[] bindings =
                AnimationUtility.GetCurveBindings(clip);
            bool hasSkeletonPath = false;
            for (int i = 0; i < bindings.Length; i++)
            {
                if (IsRootRotationBinding(bindings[i]))
                {
                    return false;
                }

                if (!string.IsNullOrEmpty(bindings[i].path) &&
                    bindings[i].path.StartsWith("Skeleton/Root"))
                {
                    hasSkeletonPath = true;
                }
            }

            AnimationClipSettings settings =
                AnimationUtility.GetAnimationClipSettings(clip);
            return hasSkeletonPath && settings.loopTime;
        }

        private static bool EnsureController(
            string controllerPath,
            ClipState[] states)
        {
            AnimatorController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    controllerPath);
            if (controller == null ||
                controller.layers == null ||
                controller.layers.Length == 0)
            {
                return false;
            }

            AnimatorStateMachine machine =
                controller.layers[0].stateMachine;
            bool changed = false;
            AnimatorState defaultState = null;
            for (int i = 0; i < states.Length; i++)
            {
                AnimationClip clip =
                    AssetDatabase.LoadAssetAtPath<AnimationClip>(
                        states[i].ClipPath);
                if (clip == null)
                {
                    continue;
                }

                AnimatorState state = FindState(machine, states[i].Name);
                if (state == null)
                {
                    state = machine.AddState(
                        states[i].Name,
                        new Vector3(280f, 80f + i * 70f, 0f));
                    changed = true;
                }

                if (state.motion != clip)
                {
                    state.motion = clip;
                    changed = true;
                }

                if (defaultState == null)
                {
                    defaultState = state;
                }
            }

            if (defaultState != null &&
                machine.defaultState != defaultState)
            {
                machine.defaultState = defaultState;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(controller);
            }

            return changed;
        }

        private static AnimatorState FindState(
            AnimatorStateMachine machine,
            string stateName)
        {
            ChildAnimatorState[] children = machine.states;
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].state != null &&
                    children[i].state.name == stateName)
                {
                    return children[i].state;
                }
            }

            return null;
        }

        private static AnimationClip LoadModelClip(string modelPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(modelPath);
            if (assets == null)
            {
                return null;
            }

            for (int i = 0; i < assets.Length; i++)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                if (clip != null &&
                    !clip.name.StartsWith("__preview"))
                {
                    return clip;
                }
            }

            return null;
        }

        private static bool IsRootRotationBinding(
            EditorCurveBinding binding)
        {
            if (!string.IsNullOrEmpty(binding.path))
            {
                return false;
            }

            string attribute = binding.propertyName ?? string.Empty;
            return attribute.StartsWith("m_LocalRotation") ||
                   attribute.StartsWith("localEulerAngles");
        }

        private static string RemapPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return path;
            }

            if (path == "Root" || path.StartsWith("Root/"))
            {
                return "Skeleton/" + path;
            }

            return path;
        }

        private readonly struct ClipState
        {
            public readonly string Name;
            public readonly string ClipPath;

            public ClipState(string name, string clipPath)
            {
                Name = name;
                ClipPath = clipPath;
            }
        }
    }
}
#endif

