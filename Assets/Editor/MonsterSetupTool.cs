using System.Collections.Generic;
using MedievalSimulator.Monster;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Configures monster FBXs (Warrok and Vampire), extracts skins, builds AnimatorControllers
    /// and Prefabs, and wires them into MonsterSpawner in MainGame.unity.
    /// </summary>
    public static class MonsterSetupTool
    {
        private const string MainGamePath = "Assets/Scenes/MainGame.unity";

        // Warrok paths
        private const string WarrokRunFbxPath = "Assets/Monsters/Warrok/Warrok W Kurniawan@Running.fbx";
        private const string WarrokAttackFbxPath = "Assets/Monsters/Warrok/Warrok W Kurniawan@Mutant Swiping.fbx";
        private const string WarrokDeathFbxPath = "Assets/Monsters/Warrok/Warrok W Kurniawan@Standing React Death Backward (1).fbx";
        private const string WarrokTexturesFolder = "Assets/Monsters/Warrok/Textures";
        private const string WarrokControllerPath = "Assets/Monsters/Warrok/MonsterAnimator.controller";
        private const string WarrokPrefabPath = "Assets/Monsters/Warrok/WarrokMonster.prefab";

        // Vampire paths
        private const string VampireRunFbxPath = "Assets/Monsters/Vampire/Vampire A Lusth@Running.fbx";
        private const string VampireAttackFbxPath = "Assets/Monsters/Vampire/Vampire A Lusth@Zombie Attack.fbx";
        private const string VampireDeathFbxPath = "Assets/Monsters/Vampire/Vampire A Lusth@Flying Back Death.fbx";
        private const string VampireTexturesFolder = "Assets/Monsters/Vampire/Textures";
        private const string VampireControllerPath = "Assets/Monsters/Vampire/VampireAnimator.controller";
        private const string VampirePrefabPath = "Assets/Monsters/Vampire/VampireMonster.prefab";

        [MenuItem("Medieval Simulator/Setup Monster in MainGame")]
        public static void SetupMonster()
        {
            GameObject warrokPrefab = SetupMonsterType(
                prefabName: "WarrokMonster",
                baseSkinnedFbxPath: WarrokDeathFbxPath,
                runFbxPath: WarrokRunFbxPath,
                attackFbxPath: WarrokAttackFbxPath,
                deathFbxPath: WarrokDeathFbxPath,
                texturesFolder: WarrokTexturesFolder,
                controllerPath: WarrokControllerPath,
                prefabPath: WarrokPrefabPath,
                colliderHeight: 2.2f,
                colliderRadius: 0.45f,
                moveSpeed: 3.8f,
                attackDamage: 15f
            );

            GameObject vampirePrefab = SetupMonsterType(
                prefabName: "VampireMonster",
                baseSkinnedFbxPath: VampireRunFbxPath,
                runFbxPath: VampireRunFbxPath,
                attackFbxPath: VampireAttackFbxPath,
                deathFbxPath: VampireDeathFbxPath,
                texturesFolder: VampireTexturesFolder,
                controllerPath: VampireControllerPath,
                prefabPath: VampirePrefabPath,
                colliderHeight: 1.9f,
                colliderRadius: 0.38f,
                moveSpeed: 4.6f,
                attackDamage: 15f
            );

            List<GameObject> prefabs = new List<GameObject>();
            if (warrokPrefab != null) prefabs.Add(warrokPrefab);
            if (vampirePrefab != null) prefabs.Add(vampirePrefab);

            if (prefabs.Count == 0)
            {
                Debug.LogError("[Medieval Simulator] No monster prefabs were created.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);

            MonsterSpawner spawner = Object.FindAnyObjectByType<MonsterSpawner>();
            if (spawner == null)
            {
                GameObject spawnerObj = new GameObject("MonsterSpawner");
                spawner = spawnerObj.AddComponent<MonsterSpawner>();
            }

            SerializedObject so = new SerializedObject(spawner);
            so.FindProperty("monsterPrefab").objectReferenceValue = prefabs[0];

            SerializedProperty prefabsProp = so.FindProperty("monsterPrefabs");
            prefabsProp.arraySize = prefabs.Count;
            for (int i = 0; i < prefabs.Count; i++)
            {
                prefabsProp.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            }

            SerializedProperty countProp = so.FindProperty("spawnCount");
            if (countProp.intValue < 3)
            {
                countProp.intValue = 3;
            }

            GameObject playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                so.FindProperty("playerTransform").objectReferenceValue = playerObj.transform;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Medieval Simulator] Configured Warrok & Vampire monsters and updated MonsterSpawner in MainGame.unity.");
        }

        private static GameObject SetupMonsterType(
            string prefabName,
            string baseSkinnedFbxPath,
            string runFbxPath,
            string attackFbxPath,
            string deathFbxPath,
            string texturesFolder,
            string controllerPath,
            string prefabPath,
            float colliderHeight,
            float colliderRadius,
            float moveSpeed,
            float attackDamage)
        {
            ConfigureMonsterFbxImport(baseSkinnedFbxPath, loopTime: baseSkinnedFbxPath == runFbxPath, sourceAvatar: null, texturesFolder: texturesFolder);

            Avatar baseAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(baseSkinnedFbxPath);
            if (runFbxPath != baseSkinnedFbxPath)
            {
                ConfigureMonsterFbxImport(runFbxPath, loopTime: true, sourceAvatar: baseAvatar, texturesFolder: null);
            }
            if (attackFbxPath != baseSkinnedFbxPath)
            {
                ConfigureMonsterFbxImport(attackFbxPath, loopTime: false, sourceAvatar: baseAvatar, texturesFolder: null);
            }
            if (deathFbxPath != baseSkinnedFbxPath)
            {
                ConfigureMonsterFbxImport(deathFbxPath, loopTime: false, sourceAvatar: baseAvatar, texturesFolder: null);
            }

            GameObject monsterModel = AssetDatabase.LoadAssetAtPath<GameObject>(baseSkinnedFbxPath);
            if (monsterModel == null)
            {
                Debug.LogWarning("[Medieval Simulator] Could not find monster FBX at " + baseSkinnedFbxPath);
                return null;
            }

            AnimatorController controller = RebuildAnimatorController(controllerPath, runFbxPath, attackFbxPath, deathFbxPath);
            return CreateOrUpdateMonsterPrefab(prefabName, monsterModel, controller, baseAvatar, prefabPath, colliderHeight, colliderRadius, moveSpeed, attackDamage);
        }

        private static void ConfigureMonsterFbxImport(string fbxPath, bool loopTime, Avatar sourceAvatar, string texturesFolder)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning("[Medieval Simulator] Could not find monster FBX at " + fbxPath);
                return;
            }

            bool extracted = false;
            if (!string.IsNullOrEmpty(texturesFolder))
            {
                EnsureFolderPath(texturesFolder);
                importer.ExtractTextures(texturesFolder);
                extracted = true;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                changed = true;
            }

            if (sourceAvatar != null && importer.sourceAvatar != sourceAvatar)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = sourceAvatar;
                changed = true;
            }
            else if (sourceAvatar == null && importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }

            ModelImporterClipAnimation[] clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].loopTime != loopTime)
                {
                    clips[i].loopTime = loopTime;
                    changed = true;
                }
            }

            if (clips.Length > 0)
            {
                importer.clipAnimations = clips;
            }

            if (changed || extracted)
            {
                importer.SaveAndReimport();
            }
        }

        private static void EnsureFolderPath(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static AnimatorController RebuildAnimatorController(string controllerPath, string runFbxPath, string attackFbxPath, string deathFbxPath)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            AnimatorState runState = sm.AddState("Running");
            AnimatorState attackState = sm.AddState("Attack");
            AnimatorState deathState = sm.AddState("Death");
            sm.defaultState = idleState;

            AnimationClip runClip = LoadAnimationClipFromFbx(runFbxPath);
            AnimationClip attackClip = LoadAnimationClipFromFbx(attackFbxPath);
            AnimationClip deathClip = LoadAnimationClipFromFbx(deathFbxPath);

            if (runClip != null)
            {
                idleState.motion = runClip;
                idleState.speed = 0f;
                runState.motion = runClip;
                runState.speed = 1f;
            }

            if (attackClip != null)
            {
                attackState.motion = attackClip;
            }

            if (deathClip != null)
            {
                deathState.motion = deathClip;
            }

            AnimatorStateTransition toRun = idleState.AddTransition(runState);
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsRunning");
            toRun.hasExitTime = false;
            toRun.duration = 0.1f;

            AnimatorStateTransition toIdle = runState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRunning");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.1f;

            AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attackState);
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.08f;
            anyToAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
            attackToIdle.hasExitTime = true;
            attackToIdle.exitTime = 0.85f;
            attackToIdle.duration = 0.15f;

            AnimatorStateTransition anyToDeath = sm.AddAnyStateTransition(deathState);
            anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            anyToDeath.hasExitTime = false;
            anyToDeath.duration = 0.1f;
            anyToDeath.canTransitionToSelf = false;

            return controller;
        }

        private static GameObject CreateOrUpdateMonsterPrefab(
            string prefabName,
            GameObject monsterModel,
            AnimatorController controller,
            Avatar avatar,
            string prefabPath,
            float colliderHeight,
            float colliderRadius,
            float moveSpeed,
            float attackDamage)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(monsterModel);
            if (instance == null) return null;

            try
            {
                instance.name = prefabName;

                CharacterController cc = instance.GetComponent<CharacterController>();
                if (cc == null) cc = instance.AddComponent<CharacterController>();
                cc.center = new Vector3(0f, colliderHeight * 0.5f, 0f);
                cc.height = colliderHeight;
                cc.radius = colliderRadius;

                Animator anim = instance.GetComponentInChildren<Animator>();
                if (anim != null && controller != null)
                {
                    anim.runtimeAnimatorController = controller;
                    anim.applyRootMotion = false;
                    if (avatar != null)
                    {
                        anim.avatar = avatar;
                    }
                }

                MonsterController mc = instance.GetComponent<MonsterController>();
                if (mc == null)
                {
                    mc = instance.AddComponent<MonsterController>();
                }

                SerializedObject mcSo = new SerializedObject(mc);
                mcSo.FindProperty("moveSpeed").floatValue = moveSpeed;
                mcSo.FindProperty("attackDamage").floatValue = attackDamage;
                mcSo.ApplyModifiedPropertiesWithoutUndo();

                return PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static AnimationClip LoadAnimationClipFromFbx(string fbxPath)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (Object obj in assets)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }
    }
}
