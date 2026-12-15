using MedievalSimulator.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Configures the player character FBXs (Jump, Run, Attack), builds PlayerAnimator.controller,
    /// and adds the Player to MainGame.unity.
    /// </summary>
    public static class PlayerSetupTool
    {
        private const string CharacterFbxPath = "Assets/Character/Kachujin G Rosales@Jumping.fbx";
        private const string IdleFbxPath = "Assets/Character/Kachujin G Rosales@Idle.fbx";
        private const string RunningFbxPath = "Assets/Character/Kachujin G Rosales@Running.fbx";
        private const string AttackFbxPath = "Assets/Character/Kachujin G Rosales@Punching.fbx";
        private const string DeathFbxPath = "Assets/Character/Kachujin G Rosales@Death From Right.fbx";
        private const string AnimatorControllerPath = "Assets/Character/PlayerAnimator.controller";
        private const string MainGamePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Medieval Simulator/Setup Player in MainGame")]
        public static void SetupPlayer()
        {
            ConfigureCharacterFbxImport(CharacterFbxPath, loopTime: false, sourceAvatar: null);

            Avatar baseAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(CharacterFbxPath);
            ConfigureCharacterFbxImport(IdleFbxPath, loopTime: true, sourceAvatar: baseAvatar);
            ConfigureCharacterFbxImport(RunningFbxPath, loopTime: true, sourceAvatar: baseAvatar);
            ConfigureCharacterFbxImport(AttackFbxPath, loopTime: false, sourceAvatar: baseAvatar);
            ConfigureCharacterFbxImport(DeathFbxPath, loopTime: false, sourceAvatar: baseAvatar);

            GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFbxPath);
            if (charPrefab == null)
            {
                Debug.LogError("[Medieval Simulator] Could not find " + CharacterFbxPath);
                return;
            }

            AnimatorController controller = RebuildAnimatorController();

            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);

            GameObject existing = GameObject.Find("Player");
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab);
            player.name = "Player";

            float mapSize = Terrain.activeTerrain != null ? Terrain.activeTerrain.terrainData.size.x : 520f;
            float spawnX = mapSize * 0.22f;
            float spawnZ = mapSize * 0.18f;
            float spawnY = Terrain.activeTerrain != null
                ? Terrain.activeTerrain.SampleHeight(new Vector3(spawnX, 0f, spawnZ)) + 0.1f
                : 7f;

            player.transform.position = new Vector3(spawnX, spawnY, spawnZ);

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc == null) cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.height = 1.8f;
            cc.radius = 0.35f;

            Animator anim = player.GetComponentInChildren<Animator>();
            if (anim != null && controller != null)
            {
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;
                if (baseAvatar != null)
                {
                    anim.avatar = baseAvatar;
                }
            }

            if (player.GetComponent<ThirdPersonPlayerController>() == null)
            {
                player.AddComponent<ThirdPersonPlayerController>();
            }

            PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
            if (playerHealth == null)
            {
                playerHealth = player.AddComponent<PlayerHealth>();
            }

            FantasyHudSetupTool.CreateOrUpdateFantasyHud(playerHealth);

            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Medieval Simulator] Configured Player (Idle, Run, Jump, Attack, Death) in MainGame.unity.");
        }

        private static void ConfigureCharacterFbxImport(string fbxPath, bool loopTime, Avatar sourceAvatar)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning("[Medieval Simulator] Could not find FBX at " + fbxPath);
                return;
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

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static AnimatorController RebuildAnimatorController()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(AnimatorControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            AnimatorState runState = sm.AddState("Running");
            AnimatorState jumpState = sm.AddState("Jumping");
            AnimatorState attackState = sm.AddState("Attack");
            AnimatorState deathState = sm.AddState("Death");
            sm.defaultState = idleState;

            AnimationClip idleClip = LoadAnimationClipFromFbx(IdleFbxPath);
            AnimationClip runClip = LoadAnimationClipFromFbx(RunningFbxPath);
            AnimationClip jumpClip = LoadAnimationClipFromFbx(CharacterFbxPath);
            AnimationClip attackClip = LoadAnimationClipFromFbx(AttackFbxPath);
            AnimationClip deathClip = LoadAnimationClipFromFbx(DeathFbxPath);

            if (idleClip != null)
            {
                idleState.motion = idleClip;
                idleState.speed = 1f;
            }

            if (runClip != null)
            {
                runState.motion = runClip;
                runState.speed = 1f;
            }

            if (jumpClip != null)
            {
                jumpState.motion = jumpClip;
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

            AnimatorStateTransition anyToJump = sm.AddAnyStateTransition(jumpState);
            anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            anyToJump.hasExitTime = false;
            anyToJump.duration = 0.08f;
            anyToJump.canTransitionToSelf = false;

            AnimatorStateTransition jumpToIdle = jumpState.AddTransition(idleState);
            jumpToIdle.hasExitTime = true;
            jumpToIdle.exitTime = 0.85f;
            jumpToIdle.duration = 0.15f;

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

        [InitializeOnLoadMethod]
        private static void AutoSetupDodgeIfNeeded()
        {
            const string rollFbxPath = "Assets/Character/Kachujin G Rosales@Stand To Roll.fbx";
            const string controllerPath = "Assets/Character/PlayerAnimator.controller";

            ModelImporter importer = AssetImporter.GetAtPath(rollFbxPath) as ModelImporter;
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (importer == null || controller == null) return;

            bool needsReimport = importer.animationType != ModelImporterAnimationType.Human;
            bool hasDodgeState = false;
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                if (child.state.name == "Dodge" && child.state.motion != null)
                {
                    hasDodgeState = true;
                    break;
                }
            }

            if (needsReimport || !hasDodgeState)
            {
                EditorApplication.delayCall += SetupDodgeAnimationAndAnimator;
            }
        }

        [MenuItem("Medieval Simulator/Setup Dodge Animation")]
        public static void SetupDodgeAnimationAndAnimator()
        {
            const string rollFbxPath = "Assets/Character/Kachujin G Rosales@Stand To Roll.fbx";
            const string idleFbxPath = "Assets/Character/Kachujin G Rosales@Idle.fbx";
            const string controllerPath = "Assets/Character/PlayerAnimator.controller";

            ModelImporter importer = AssetImporter.GetAtPath(rollFbxPath) as ModelImporter;
            if (importer != null && (importer.animationType != ModelImporterAnimationType.Human || importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther))
            {
                importer.animationType = ModelImporterAnimationType.Human;
                Avatar playerAvatar = AssetDatabase.LoadAssetAtPath<Avatar>(idleFbxPath);
                if (playerAvatar != null)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    importer.sourceAvatar = playerAvatar;
                }
                importer.SaveAndReimport();
            }

            AnimationClip rollClip = LoadAnimationClipFromFbx(rollFbxPath);
            if (rollClip == null)
            {
                Debug.LogError("[Medieval Simulator] Could not find AnimationClip in " + rollFbxPath);
                return;
            }

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                Debug.LogError("[Medieval Simulator] Could not find AnimatorController at " + controllerPath);
                return;
            }

            bool hasDodgeParam = false;
            foreach (AnimatorControllerParameter param in controller.parameters)
            {
                if (param.name == "Dodge")
                {
                    hasDodgeParam = true;
                    break;
                }
            }
            if (!hasDodgeParam)
            {
                controller.AddParameter("Dodge", AnimatorControllerParameterType.Trigger);
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState dodgeState = null;
            AnimatorState idleState = null;
            foreach (ChildAnimatorState child in sm.states)
            {
                if (child.state.name == "Dodge") dodgeState = child.state;
                if (child.state.name == "Idle") idleState = child.state;
            }

            if (dodgeState == null)
            {
                dodgeState = sm.AddState("Dodge");
                dodgeState.motion = rollClip;

                AnimatorStateTransition anyToDodge = sm.AddAnyStateTransition(dodgeState);
                anyToDodge.AddCondition(AnimatorConditionMode.If, 0f, "Dodge");
                anyToDodge.hasExitTime = false;
                anyToDodge.duration = 0.08f;
                anyToDodge.canTransitionToSelf = false;

                if (idleState != null)
                {
                    AnimatorStateTransition dodgeToIdle = dodgeState.AddTransition(idleState);
                    dodgeToIdle.hasExitTime = true;
                    dodgeToIdle.exitTime = 0.85f;
                    dodgeToIdle.duration = 0.12f;
                }
            }
            else
            {
                dodgeState.motion = rollClip;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[Medieval Simulator] Dodge animation and PlayerAnimator configured successfully.");
        }
    }
}
