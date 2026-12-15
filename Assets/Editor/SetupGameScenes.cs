using System.Collections.Generic;
using MedievalSimulator.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Generates MainMenu.unity and DeathScreen.unity with wired UI and updates Build Settings.
    /// </summary>
    public static class SetupGameScenes
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string MainGamePath = "Assets/Scenes/MainGame.unity";
        private const string PauseMenuPath = "Assets/Scenes/PauseMenu.unity";
        private const string DeathScreenPath = "Assets/Scenes/DeathScreen.unity";

        [MenuItem("Medieval Simulator/Setup Game Scenes")]
        public static void GenerateScenes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            CreateMainMenuScene();
            CreatePauseMenuScene();
            CreateDeathScreenScene();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Medieval Simulator] Created MainMenu.unity, PauseMenu.unity, DeathScreen.unity and updated Build Settings.");
        }

        [MenuItem("Medieval Simulator/Setup Main Menu (3D Fantasy)")]
        public static void SetupMainMenuOnly()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            CreateMainMenuScene();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Medieval Simulator] Created 3D Fantasy MainMenu.unity and updated Build Settings.");
        }

        [MenuItem("Medieval Simulator/Setup Pause Menu Scene")]
        public static void SetupPauseMenuOnly()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            CreatePauseMenuScene();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Medieval Simulator] Created PauseMenu.unity and updated Build Settings.");
        }

        private static void CreateMainMenuScene()
        {
            FantasyHudSetupTool.EnsureFantasySpritesExist();
            Sprite frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/FantasyHUD/FantasyBarFrame.png");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildMainMenu3DDiorama();

            Canvas canvas = CreateCanvasAndEventSystem("MainMenuCanvas");

            // Left-side subtle dark gradient/backing so 3D world & hero stay clearly visible
            GameObject mainPanel = CreatePanel("MainPanel", canvas.transform, new Color(0f, 0f, 0f, 0f));
            StretchFull(mainPanel.GetComponent<RectTransform>());

            GameObject leftCard = CreateFantasyPanel("MenuCard", mainPanel.transform, new Vector2(460, 480), frameSprite);
            RectTransform leftCardRect = leftCard.GetComponent<RectTransform>();
            leftCardRect.anchorMin = new Vector2(0f, 0.5f);
            leftCardRect.anchorMax = new Vector2(0f, 0.5f);
            leftCardRect.pivot = new Vector2(0f, 0.5f);
            leftCardRect.anchoredPosition = new Vector2(72f, 0f);
            if (leftCard.TryGetComponent(out Image cardImg))
            {
                cardImg.color = new Color(0.08f, 0.05f, 0.05f, 0.80f);
            }

            Text title = CreateText("TitleText", leftCard.transform, "MEDIEVAL\nSIMULATOR", 44, new Vector2(0, 152), new Vector2(420, 110), new Color(0.97f, 0.84f, 0.48f, 1f));
            title.fontStyle = FontStyle.Bold;
            AddOutlineAndShadow(title.gameObject);

            Text subtitle = CreateText("SubtitleText", leftCard.transform, "~ Chronicles of the Valley ~", 18, new Vector2(0, 86), new Vector2(380, 30), new Color(0.90f, 0.82f, 0.65f, 1f));
            subtitle.fontStyle = FontStyle.Italic;
            AddOutlineAndShadow(subtitle.gameObject);
            CreateGoldDivider("TitleDivider", leftCard.transform, new Vector2(0, 62), 310f);

            Button startBtn = CreateFantasyButton("StartGameButton", leftCard.transform, "Start Game", new Vector2(0, -2), new Vector2(320, 62), frameSprite, isPrimary: true);
            Button settingsBtn = CreateFantasyButton("SettingsButton", leftCard.transform, "Settings", new Vector2(0, -82), new Vector2(320, 62), frameSprite, isPrimary: false);
            Button quitBtn = CreateFantasyButton("QuitButton", leftCard.transform, "Quit", new Vector2(0, -162), new Vector2(320, 62), frameSprite, isPrimary: false);

            // Fantasy Settings Panel
            GameObject settingsPanel = CreateFantasyPanel("SettingsPanel", canvas.transform, new Vector2(620, 480), frameSprite);

            Text settingsTitle = CreateText("SettingsTitle", settingsPanel.transform, "SETTINGS", 42, new Vector2(0, 180), new Vector2(400, 65), new Color(0.97f, 0.84f, 0.48f, 1f));
            settingsTitle.fontStyle = FontStyle.Bold;
            AddOutlineAndShadow(settingsTitle.gameObject);
            CreateGoldDivider("SettingsDivider", settingsPanel.transform, new Vector2(0, 140), 380f);

            Text volLabel = CreateText("VolumeLabel", settingsPanel.transform, "Master Volume", 23, new Vector2(-155, 78), new Vector2(220, 40), new Color(0.96f, 0.90f, 0.76f, 1f));
            AddOutlineAndShadow(volLabel.gameObject);
            Slider volumeSlider = CreateSlider("VolumeSlider", settingsPanel.transform, new Vector2(105, 78), new Vector2(240, 28));
            StyleFantasySlider(volumeSlider);

            Text qualLabel = CreateText("QualityLabel", settingsPanel.transform, "Graphics Quality", 23, new Vector2(-155, 8), new Vector2(220, 40), new Color(0.96f, 0.90f, 0.76f, 1f));
            AddOutlineAndShadow(qualLabel.gameObject);
            Dropdown qualityDropdown = CreateDropdown("QualityDropdown", settingsPanel.transform, new Vector2(105, 8), new Vector2(240, 40));
            StyleFantasyDropdown(qualityDropdown);

            Text fullLabel = CreateText("FullscreenLabel", settingsPanel.transform, "Fullscreen", 23, new Vector2(-155, -62), new Vector2(220, 40), new Color(0.96f, 0.90f, 0.76f, 1f));
            AddOutlineAndShadow(fullLabel.gameObject);
            Toggle fullscreenToggle = CreateToggle("FullscreenToggle", settingsPanel.transform, new Vector2(15, -62));

            Button backBtn = CreateFantasyButton("BackButton", settingsPanel.transform, "Back", new Vector2(0, -162), new Vector2(240, 56), frameSprite, isPrimary: false);

            // Wire MainMenuUI
            MainMenuUI menuUI = canvas.gameObject.AddComponent<MainMenuUI>();
            SerializedObject so = new SerializedObject(menuUI);
            so.FindProperty("mainPanel").objectReferenceValue = mainPanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("volumeSlider").objectReferenceValue = volumeSlider;
            so.FindProperty("qualityDropdown").objectReferenceValue = qualityDropdown;
            so.FindProperty("fullscreenToggle").objectReferenceValue = fullscreenToggle;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(startBtn.onClick, menuUI.OnStartGameClicked);
            UnityEventTools.AddPersistentListener(settingsBtn.onClick, menuUI.OnSettingsClicked);
            UnityEventTools.AddPersistentListener(quitBtn.onClick, menuUI.OnQuitClicked);
            UnityEventTools.AddPersistentListener(backBtn.onClick, menuUI.OnBackFromSettingsClicked);

            settingsPanel.SetActive(false);
            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        private static void BuildMainMenu3DDiorama()
        {
            // Golden-hour fantasy lighting & atmospheric fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.58f, 0.64f, 0.76f, 1f);
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.54f, 1f);

            Light[] lights = Object.FindObjectsByType<Light>();
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1f, 0.86f, 0.66f, 1f);
                    l.intensity = 1.5f;
                    l.transform.rotation = Quaternion.Euler(22f, -35f, 0f);
                }
            }

            // Grassy ground using existing FantasyGrassTex
            GameObject dioramaRoot = new GameObject("Fantasy3DBackground");
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "MenuGround";
            ground.transform.SetParent(dioramaRoot.transform);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(14f, 1f, 14f);

            Texture2D grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Scenes/FantasyGrassTex.png");
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (urpLit != null)
            {
                Material groundMat = new Material(urpLit);
                groundMat.color = new Color(0.28f, 0.50f, 0.24f, 1f);
                if (grassTex != null)
                {
                    groundMat.mainTexture = grassTex;
                    groundMat.mainTextureScale = new Vector2(28f, 28f);
                }
                ground.GetComponent<Renderer>().sharedMaterial = groundMat;
            }

            // Hero Character standing on the right side
            GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Character/Kachujin G Rosales@Jumping.fbx");
            if (charPrefab != null)
            {
                GameObject hero = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab, dioramaRoot.transform);
                hero.name = "MenuHero";
                hero.transform.position = new Vector3(1.65f, 0f, -0.6f);
                hero.transform.rotation = Quaternion.Euler(0f, 160f, 0f);

                Animator anim = hero.GetComponentInChildren<Animator>();
                UnityEditor.Animations.AnimatorController controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Character/PlayerAnimator.controller");
                Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>("Assets/Character/Kachujin G Rosales@Jumping.fbx");
                if (anim != null)
                {
                    if (controller != null) anim.runtimeAnimatorController = controller;
                    if (avatar != null) anim.avatar = avatar;
                    anim.applyRootMotion = false;
                }
            }

            // Warm accent light near hero
            GameObject warmLightObj = new GameObject("HeroWarmLight");
            warmLightObj.transform.SetParent(dioramaRoot.transform);
            warmLightObj.transform.position = new Vector3(2.8f, 2.2f, -2.2f);
            Light warmLight = warmLightObj.AddComponent<Light>();
            warmLight.type = LightType.Point;
            warmLight.color = new Color(1f, 0.72f, 0.36f, 1f);
            warmLight.range = 10f;
            warmLight.intensity = 2.5f;

            // Place Polytope Studio trees, rocks, shrubs, mushrooms, and village structures in the background
            Random.InitState(404);
            ScatterMenuProps("Assets/Enviroment/Polytope Studio/Lowpoly_Environments/Prefabs/Trees", dioramaRoot.transform, "MenuTrees", 48, 8f, 38f, 0.9f, 1.6f);
            ScatterMenuProps("Assets/Enviroment/Polytope Studio/Lowpoly_Environments/Prefabs/Rocks", dioramaRoot.transform, "MenuRocks", 18, 6f, 30f, 0.8f, 1.5f);
            ScatterMenuProps("Assets/Enviroment/Polytope Studio/Lowpoly_Environments/Prefabs/Shrubs", dioramaRoot.transform, "MenuShrubs", 26, 4.5f, 22f, 0.85f, 1.3f);
            ScatterMenuProps("Assets/Enviroment/Polytope Studio/Lowpoly_Environments/Prefabs/Mushrooms", dioramaRoot.transform, "MenuMushrooms", 18, 3.5f, 14f, 0.8f, 1.3f);
            ScatterMenuProps("Assets/Enviroment/Polytope Studio/Lowpoly_Village/Prefabs", dioramaRoot.transform, "MenuVillage", 5, 14f, 26f, 0.95f, 1.05f);

            // Position Main Camera with gentle cinematic sway
            if (Camera.main != null)
            {
                Camera.main.transform.position = new Vector3(0.45f, 1.75f, -4.9f);
                Camera.main.transform.LookAt(new Vector3(0.85f, 1.25f, 0f));
                Camera.main.gameObject.AddComponent<MainMenuCameraOrbit>();
            }
        }

        private static void ScatterMenuProps(string folderPath, Transform parent, string groupName, int count, float minDist, float maxDist, float minScale, float maxScale)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
            if (guids.Length == 0) return;

            GameObject group = new GameObject(groupName);
            group.transform.SetParent(parent);

            for (int i = 0; i < count; i++)
            {
                // Favor background arc behind the hero/menu (-80 deg to +80 deg in +Z)
                float angle = Random.Range(-115f, 115f) * Mathf.Deg2Rad;
                float dist = Random.Range(minDist, maxDist);
                float x = Mathf.Sin(angle) * dist + 0.8f;
                float z = Mathf.Cos(angle) * dist;

                string path = AssetDatabase.GUIDToAssetPath(guids[Random.Range(0, guids.Length)]);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                inst.transform.position = new Vector3(x, 0f, z);
                inst.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                inst.transform.localScale = Vector3.one * Random.Range(minScale, maxScale);
            }
        }

        private static void CreateDeathScreenScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Canvas canvas = CreateCanvasAndEventSystem("DeathScreenCanvas");

            GameObject bg = CreatePanel("Background", canvas.transform, new Color(0.14f, 0.03f, 0.03f, 1f));
            StretchFull(bg.GetComponent<RectTransform>());

            CreateText("YouDiedText", canvas.transform, "YOU DIED", 72, new Vector2(0, 160), new Vector2(700, 110), new Color(0.88f, 0.18f, 0.18f, 1f));
            Button playAgainBtn = CreateButton("PlayAgainButton", canvas.transform, "Play Again", new Vector2(0, 15), new Vector2(320, 65));
            Button mainMenuBtn = CreateButton("MainMenuButton", canvas.transform, "Main Menu", new Vector2(0, -70), new Vector2(320, 65));
            Button quitBtn = CreateButton("QuitButton", canvas.transform, "Quit", new Vector2(0, -155), new Vector2(320, 65));

            DeathScreenUI deathUI = canvas.gameObject.AddComponent<DeathScreenUI>();
            UnityEventTools.AddPersistentListener(playAgainBtn.onClick, deathUI.OnPlayAgainClicked);
            UnityEventTools.AddPersistentListener(mainMenuBtn.onClick, deathUI.OnMainMenuClicked);
            UnityEventTools.AddPersistentListener(quitBtn.onClick, deathUI.OnQuitClicked);

            EditorSceneManager.SaveScene(scene, DeathScreenPath);
        }

        private static void CreatePauseMenuScene()
        {
            FantasyHudSetupTool.EnsureFantasySpritesExist();
            Sprite frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/FantasyHUD/FantasyBarFrame.png");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Canvas canvas = CreateCanvasAndEventSystem("PauseMenuCanvas");
            canvas.sortingOrder = 50;

            // Deep atmospheric dark vignette over the paused world
            GameObject bg = CreatePanel("PauseOverlay", canvas.transform, new Color(0.04f, 0.03f, 0.04f, 0.78f));
            StretchFull(bg.GetComponent<RectTransform>());

            // Fantasy Pause Panel (dark obsidian-mahogany with ornate gold border)
            GameObject pausePanel = CreateFantasyPanel("PausePanel", canvas.transform, new Vector2(480, 460), frameSprite);

            Text pauseTitle = CreateText("PauseTitle", pausePanel.transform, "PAUSED", 46, new Vector2(0, 165), new Vector2(400, 68), new Color(0.97f, 0.84f, 0.48f, 1f));
            pauseTitle.fontStyle = FontStyle.Bold;
            AddOutlineAndShadow(pauseTitle.gameObject);
            CreateGoldDivider("TitleDivider", pausePanel.transform, new Vector2(0, 122), 300f);

            Button resumeBtn = CreateFantasyButton("ResumeButton", pausePanel.transform, "Resume", new Vector2(0, 48), new Vector2(320, 62), frameSprite, isPrimary: true);
            Button settingsBtn = CreateFantasyButton("SettingsButton", pausePanel.transform, "Settings", new Vector2(0, -34), new Vector2(320, 62), frameSprite, isPrimary: false);
            Button backToStartBtn = CreateFantasyButton("BackToStartGameButton", pausePanel.transform, "Back to Start Game", new Vector2(0, -116), new Vector2(320, 62), frameSprite, isPrimary: false);

            // Fantasy Settings Panel
            GameObject settingsPanel = CreateFantasyPanel("SettingsPanel", canvas.transform, new Vector2(620, 480), frameSprite);

            Text settingsTitle = CreateText("SettingsTitle", settingsPanel.transform, "SETTINGS", 42, new Vector2(0, 180), new Vector2(400, 65), new Color(0.97f, 0.84f, 0.48f, 1f));
            settingsTitle.fontStyle = FontStyle.Bold;
            AddOutlineAndShadow(settingsTitle.gameObject);
            CreateGoldDivider("SettingsDivider", settingsPanel.transform, new Vector2(0, 140), 380f);

            Text volLabel = CreateText("VolumeLabel", settingsPanel.transform, "Master Volume", 23, new Vector2(-155, 78), new Vector2(220, 40), new Color(0.96f, 0.90f, 0.76f, 1f));
            AddOutlineAndShadow(volLabel.gameObject);
            Slider volumeSlider = CreateSlider("VolumeSlider", settingsPanel.transform, new Vector2(105, 78), new Vector2(240, 28));
            StyleFantasySlider(volumeSlider);

            Text qualLabel = CreateText("QualityLabel", settingsPanel.transform, "Graphics Quality", 23, new Vector2(-155, 8), new Vector2(220, 40), new Color(0.96f, 0.90f, 0.76f, 1f));
            AddOutlineAndShadow(qualLabel.gameObject);
            Dropdown qualityDropdown = CreateDropdown("QualityDropdown", settingsPanel.transform, new Vector2(105, 8), new Vector2(240, 40));
            StyleFantasyDropdown(qualityDropdown);

            Text fullLabel = CreateText("FullscreenLabel", settingsPanel.transform, "Fullscreen", 23, new Vector2(-155, -62), new Vector2(220, 40), new Color(0.96f, 0.90f, 0.76f, 1f));
            AddOutlineAndShadow(fullLabel.gameObject);
            Toggle fullscreenToggle = CreateToggle("FullscreenToggle", settingsPanel.transform, new Vector2(15, -62));

            Button backBtn = CreateFantasyButton("BackButton", settingsPanel.transform, "Back", new Vector2(0, -162), new Vector2(240, 56), frameSprite, isPrimary: false);

            // Wire PauseMenuUI
            PauseMenuUI pauseUI = canvas.gameObject.AddComponent<PauseMenuUI>();
            SerializedObject so = new SerializedObject(pauseUI);
            so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("volumeSlider").objectReferenceValue = volumeSlider;
            so.FindProperty("qualityDropdown").objectReferenceValue = qualityDropdown;
            so.FindProperty("fullscreenToggle").objectReferenceValue = fullscreenToggle;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseUI.OnResumeClicked);
            UnityEventTools.AddPersistentListener(settingsBtn.onClick, pauseUI.OnSettingsClicked);
            UnityEventTools.AddPersistentListener(backToStartBtn.onClick, pauseUI.OnBackToStartGameClicked);
            UnityEventTools.AddPersistentListener(backBtn.onClick, pauseUI.OnBackFromSettingsClicked);

            settingsPanel.SetActive(false);
            EditorSceneManager.SaveScene(scene, PauseMenuPath);
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(MainGamePath, true),
                new EditorBuildSettingsScene(PauseMenuPath, true),
                new EditorBuildSettingsScene(DeathScreenPath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Canvas CreateCanvasAndEventSystem(string name)
        {
            GameObject canvasObj = new GameObject(name);
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif
            return canvas;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image img = panel.AddComponent<Image>();
            img.color = color;
            return panel;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, Vector2 pos, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Text text = obj.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Image img = obj.AddComponent<Image>();
            img.color = new Color(0.22f, 0.25f, 0.32f, 1f);
            Button btn = obj.AddComponent<Button>();
            CreateText("Text", obj.transform, label, 28, Vector2.zero, size, Color.white);
            return btn;
        }

        private static Slider CreateSlider(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject sliderObj = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObj.name = name;
            sliderObj.transform.SetParent(parent, false);
            RectTransform rect = sliderObj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return sliderObj.GetComponent<Slider>();
        }

        private static Dropdown CreateDropdown(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject ddObj = DefaultControls.CreateDropdown(new DefaultControls.Resources());
            ddObj.name = name;
            ddObj.transform.SetParent(parent, false);
            RectTransform rect = ddObj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            return ddObj.GetComponent<Dropdown>();
        }

        private static Toggle CreateToggle(string name, Transform parent, Vector2 pos)
        {
            GameObject toggleObj = DefaultControls.CreateToggle(new DefaultControls.Resources());
            toggleObj.name = name;
            toggleObj.transform.SetParent(parent, false);
            RectTransform rect = toggleObj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            return toggleObj.GetComponent<Toggle>();
        }

        private static GameObject CreateFantasyPanel(string name, Transform parent, Vector2 size, Sprite frameSprite)
        {
            GameObject panel = CreatePanel(name, parent, new Color(0.10f, 0.07f, 0.06f, 0.94f));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = size;

            if (frameSprite != null)
            {
                GameObject border = new GameObject("OrnateBorder");
                border.transform.SetParent(panel.transform, false);
                RectTransform borderRect = border.AddComponent<RectTransform>();
                StretchFull(borderRect);
                Image borderImg = border.AddComponent<Image>();
                borderImg.sprite = frameSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = new Color(0.95f, 0.80f, 0.42f, 1f);
                borderImg.raycastTarget = false;
            }

            return panel;
        }

        private static Button CreateFantasyButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Sprite frameSprite, bool isPrimary)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            img.color = isPrimary
                ? new Color(0.45f, 0.13f, 0.12f, 1f)
                : new Color(0.19f, 0.14f, 0.12f, 1f);

            Button btn = obj.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.22f, 1.12f, 0.92f, 1f);
            colors.pressedColor = new Color(0.80f, 0.72f, 0.58f, 1f);
            btn.colors = colors;

            if (frameSprite != null)
            {
                GameObject border = new GameObject("GoldFrame");
                border.transform.SetParent(obj.transform, false);
                RectTransform borderRect = border.AddComponent<RectTransform>();
                StretchFull(borderRect);
                Image borderImg = border.AddComponent<Image>();
                borderImg.sprite = frameSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.color = new Color(0.92f, 0.76f, 0.38f, 1f);
                borderImg.raycastTarget = false;
            }

            Text txt = CreateText("Text", obj.transform, label, 26, Vector2.zero, size, new Color(1f, 0.95f, 0.82f, 1f));
            txt.fontStyle = FontStyle.Bold;
            AddOutlineAndShadow(txt.gameObject);
            return btn;
        }

        private static void CreateGoldDivider(string name, Transform parent, Vector2 pos, float width)
        {
            GameObject div = new GameObject(name);
            div.transform.SetParent(parent, false);
            RectTransform rect = div.AddComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(width, 2f);
            Image img = div.AddComponent<Image>();
            img.color = new Color(0.88f, 0.72f, 0.34f, 0.85f);
            img.raycastTarget = false;
        }

        private static void StyleFantasySlider(Slider slider)
        {
            if (slider == null) return;
            Transform bg = slider.transform.Find("Background");
            if (bg != null && bg.TryGetComponent(out Image bgImg))
            {
                bgImg.color = new Color(0.14f, 0.10f, 0.08f, 1f);
            }
            if (slider.fillRect != null && slider.fillRect.TryGetComponent(out Image fillImg))
            {
                fillImg.color = new Color(0.88f, 0.68f, 0.26f, 1f);
            }
            if (slider.handleRect != null && slider.handleRect.TryGetComponent(out Image handleImg))
            {
                handleImg.color = new Color(0.98f, 0.88f, 0.58f, 1f);
            }
        }

        private static void StyleFantasyDropdown(Dropdown dropdown)
        {
            if (dropdown == null) return;
            if (dropdown.TryGetComponent(out Image bgImg))
            {
                bgImg.color = new Color(0.19f, 0.14f, 0.12f, 1f);
            }
            if (dropdown.captionText != null)
            {
                dropdown.captionText.color = new Color(0.98f, 0.92f, 0.78f, 1f);
            }
        }

        private static void AddOutlineAndShadow(GameObject textObj)
        {
            Outline outline = textObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.03f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }
    }
}
