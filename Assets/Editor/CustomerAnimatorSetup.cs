using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ScoopZ.Editor
{
    [InitializeOnLoad]
    public static class CustomerAnimatorSetup
    {
        private static readonly string[] AnimationPaths =
        {
            "Assets/ART/Animations/Dance 1.fbx",
            "Assets/ART/Animations/Dance 2.fbx",
            "Assets/ART/Animations/Dance 3.fbx",
            "Assets/ART/Animations/Dance 4.fbx",
            "Assets/ART/Animations/Dance 5.fbx",
            "Assets/ART/Animations/Pan Attack.fbx"
        };

        private static readonly string[] StateNames =
        {
            "Dance",
            "Dance 2",
            "Dance 3",
            "Dance 4",
            "Dance 5",
            "Pan Attack"
        };

        static CustomerAnimatorSetup()
        {
            EditorApplication.delayCall += Apply;
        }

        [MenuItem("ScoopZ/Setup Customer Animator")]
        public static void Apply()
        {
            bool reimported = false;
            for (int i = 0; i < AnimationPaths.Length; i++)
            {
                reimported |= EnsureHumanoidImport(AnimationPaths[i]);
            }

            if (reimported)
            {
                EditorApplication.delayCall += AssignClips;
                return;
            }

            AssignClips();
        }

        private static bool EnsureHumanoidImport(string path)
        {
            ModelImporter importer =
                AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                return false;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup =
                    ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }

            ModelImporterClipAnimation[] clips =
                importer.clipAnimations != null &&
                importer.clipAnimations.Length > 0
                    ? importer.clipAnimations
                    : importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                bool clipsChanged = false;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i].lockRootHeightY &&
                        clips[i].keepOriginalPositionY &&
                        clips[i].heightFromFeet &&
                        clips[i].lockRootPositionXZ &&
                        clips[i].keepOriginalPositionXZ &&
                        !clips[i].loopTime)
                    {
                        continue;
                    }

                    clips[i].lockRootHeightY = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].heightFromFeet = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalPositionXZ = true;
                    clips[i].loopTime = false;
                    clipsChanged = true;
                }

                if (clipsChanged)
                {
                    importer.clipAnimations = clips;
                    changed = true;
                }
            }

            if (!changed)
            {
                return false;
            }

            importer.SaveAndReimport();
            return true;
        }

        private static void AssignClips()
        {
            AnimatorController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    "Assets/ART/Animations/CustomerWalk.controller");
            if (controller == null)
            {
                return;
            }

            AnimationClip[] clips = new AnimationClip[AnimationPaths.Length];
            for (int i = 0; i < AnimationPaths.Length; i++)
            {
                clips[i] = LoadClip(AnimationPaths[i]);
            }

            AnimatorStateMachine stateMachine =
                controller.layers[0].stateMachine;
            bool changed = false;
            for (int i = 0; i < StateNames.Length; i++)
            {
                if (clips[i] == null)
                {
                    continue;
                }

                changed |= AssignStateMotion(
                    stateMachine,
                    StateNames[i],
                    clips[i]);
            }

            if (changed)
            {
                EditorUtility.SetDirty(controller);
            }

            AssignCustomerPrefabClips(clips);
            AssetDatabase.SaveAssets();
        }

        private static bool AssignStateMotion(
            AnimatorStateMachine stateMachine,
            string stateName,
            AnimationClip clip)
        {
            ChildAnimatorState[] states = stateMachine.states;
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i].state == null ||
                    states[i].state.name != stateName)
                {
                    continue;
                }

                if (states[i].state.motion == clip)
                {
                    return false;
                }

                states[i].state.motion = clip;
                EditorUtility.SetDirty(states[i].state);
                return true;
            }

            return false;
        }

        private static void AssignCustomerPrefabClips(AnimationClip[] clips)
        {
            const string prefabPath = "Assets/Prefabs/Customer.prefab";
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null)
            {
                return;
            }

            CustomerController customer =
                prefabRoot.GetComponent<CustomerController>();
            if (customer == null)
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
                return;
            }

            SerializedObject serialized = new SerializedObject(customer);
            SerializedProperty danceClips =
                serialized.FindProperty("danceClips");
            SerializedProperty panAttackClip =
                serialized.FindProperty("panAttackClip");
            bool changed = false;
            if (danceClips != null)
            {
                danceClips.arraySize = 5;
                for (int i = 0; i < 5; i++)
                {
                    if (clips[i] == null)
                    {
                        continue;
                    }

                    SerializedProperty element =
                        danceClips.GetArrayElementAtIndex(i);
                    if (element.objectReferenceValue != clips[i])
                    {
                        element.objectReferenceValue = clips[i];
                        changed = true;
                    }
                }
            }

            if (panAttackClip != null &&
                clips[5] != null &&
                panAttackClip.objectReferenceValue != clips[5])
            {
                panAttackClip.objectReferenceValue = clips[5];
                changed = true;
            }

            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            }

            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        private static AnimationClip LoadClip(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                if (clip != null &&
                    !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }

            return null;
        }
    }
}
