using System.IO;
using MedievalSimulator.Player;
using MedievalSimulator.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Generates fantasy-styled UI sprites and builds the top-right Health & Mana HUD in MainGame.unity.
    /// </summary>
    public static class FantasyHudSetupTool
    {
        private const string HudFolder = "Assets/UI/FantasyHUD";
        private const string FrameSpritePath = HudFolder + "/FantasyBarFrame.png";
        private const string FillSpritePath = HudFolder + "/FantasyBarFill.png";
        private const string CrestSpritePath = HudFolder + "/FantasyDiamondCrest.png";
        private const string StaminaArcSpritePath = HudFolder + "/FantasyStaminaArc.png";
        private const string MainGamePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Medieval Simulator/Setup Fantasy HUD in MainGame")]
        public static void SetupFantasyHudMenu()
        {
            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);
            PlayerHealth playerHealth = Object.FindFirstObjectByType<PlayerHealth>();

            CreateOrUpdateFantasyHud(playerHealth);

            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Medieval Simulator] Created Fantasy Health & Mana HUD at top-right of MainGame.unity.");
        }

        public static void CreateOrUpdateFantasyHud(PlayerHealth playerHealth)
        {
            EnsureFantasySpritesExist();

            Sprite frameSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FrameSpritePath);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(FillSpritePath);
            Sprite crestSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CrestSpritePath);
            Sprite staminaArcSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StaminaArcSpritePath);
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject existingCanvas = GameObject.Find("PlayerHudCanvas");
            if (existingCanvas != null)
            {
                Object.DestroyImmediate(existingCanvas);
            }

            GameObject canvasObj = new GameObject("PlayerHudCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Top-left container (transparent, no gray background frame)
            GameObject container = CreateUiObject("FantasyVitalsContainer", canvasObj.transform);
            RectTransform containerRect = container.GetComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0f, 1f);
            containerRect.anchorMax = new Vector2(0f, 1f);
            containerRect.pivot = new Vector2(0f, 1f);
            containerRect.anchoredPosition = new Vector2(28f, -24f);
            containerRect.sizeDelta = new Vector2(330f, 84f);

            // Health Bar (top row inside container)
            CreateFantasyBar(
                parent: container.transform,
                barName: "HealthBar",
                label: "HP",
                anchoredPos: new Vector2(18f, -4f),
                barSize: new Vector2(292f, 28f),
                fillColor: new Color(0.82f, 0.14f, 0.16f, 1f),
                trailColor: new Color(0.95f, 0.62f, 0.16f, 0.90f),
                crestColor: new Color(0.90f, 0.20f, 0.22f, 1f),
                frameColor: new Color(0.95f, 0.80f, 0.42f, 1f),
                frameSprite: frameSprite,
                fillSprite: fillSprite,
                crestSprite: crestSprite,
                font: uiFont,
                out Image healthFill,
                out Image healthTrail,
                out Text healthText
            );

            // Mana Bar (second row, same size and alignment as HealthBar)
            CreateFantasyBar(
                parent: container.transform,
                barName: "ManaBar",
                label: "MP",
                anchoredPos: new Vector2(18f, -44f),
                barSize: new Vector2(292f, 28f),
                fillColor: new Color(0.16f, 0.45f, 0.92f, 1f),
                trailColor: Color.clear,
                crestColor: new Color(0.28f, 0.72f, 1.00f, 1f),
                frameColor: new Color(0.95f, 0.80f, 0.42f, 1f),
                frameSprite: frameSprite,
                fillSprite: fillSprite,
                crestSprite: crestSprite,
                font: uiFont,
                out Image manaFill,
                out _,
                out Text manaText
            );

            // Small curved orange Stamina arc near center-right of the character
            GameObject staminaRoot = CreateUiObject("StaminaArc", canvasObj.transform);
            RectTransform staminaRect = staminaRoot.GetComponent<RectTransform>();
            staminaRect.anchorMin = new Vector2(0.5f, 0.5f);
            staminaRect.anchorMax = new Vector2(0.5f, 0.5f);
            staminaRect.pivot = new Vector2(0.5f, 0.5f);
            staminaRect.anchoredPosition = new Vector2(130f, -10f);
            staminaRect.sizeDelta = new Vector2(104f, 104f);

            CanvasGroup staminaGroup = staminaRoot.AddComponent<CanvasGroup>();
            staminaGroup.alpha = 0f;

            GameObject staminaBgObj = CreateUiObject("StaminaBg", staminaRoot.transform);
            StretchFull(staminaBgObj.GetComponent<RectTransform>(), 0f);
            Image staminaBgImg = staminaBgObj.AddComponent<Image>();
            staminaBgImg.sprite = staminaArcSprite;
            staminaBgImg.color = new Color(0.10f, 0.08f, 0.06f, 0.72f);

            GameObject staminaFillObj = CreateUiObject("StaminaFill", staminaRoot.transform);
            StretchFull(staminaFillObj.GetComponent<RectTransform>(), 0f);
            Image staminaFillImg = staminaFillObj.AddComponent<Image>();
            staminaFillImg.sprite = staminaArcSprite;
            staminaFillImg.type = Image.Type.Filled;
            staminaFillImg.fillMethod = Image.FillMethod.Radial360;
            staminaFillImg.fillOrigin = (int)Image.Origin360.Top;
            staminaFillImg.fillClockwise = true;
            staminaFillImg.fillAmount = 135f / 360f;
            staminaFillImg.color = new Color(1.00f, 0.55f, 0.10f, 1f);

            // Wire PlayerHudUI
            PlayerHudUI hudUi = canvasObj.AddComponent<PlayerHudUI>();
            SerializedObject so = new SerializedObject(hudUi);
            so.FindProperty("playerHealth").objectReferenceValue = playerHealth;
            so.FindProperty("playerController").objectReferenceValue = playerHealth != null
                ? playerHealth.GetComponent<ThirdPersonPlayerController>()
                : null;
            so.FindProperty("healthFillImage").objectReferenceValue = healthFill;
            so.FindProperty("healthTrailImage").objectReferenceValue = healthTrail;
            so.FindProperty("healthValueText").objectReferenceValue = healthText;
            so.FindProperty("manaFillImage").objectReferenceValue = manaFill;
            so.FindProperty("manaValueText").objectReferenceValue = manaText;
            so.FindProperty("staminaGroup").objectReferenceValue = staminaGroup;
            so.FindProperty("staminaFillImage").objectReferenceValue = staminaFillImg;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateFantasyBar(
            Transform parent,
            string barName,
            string label,
            Vector2 anchoredPos,
            Vector2 barSize,
            Color fillColor,
            Color trailColor,
            Color crestColor,
            Color frameColor,
            Sprite frameSprite,
            Sprite fillSprite,
            Sprite crestSprite,
            Font font,
            out Image fillImage,
            out Image trailImage,
            out Text valueText)
        {
            GameObject barRoot = CreateUiObject(barName, parent);
            RectTransform barRect = barRoot.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = anchoredPos;
            barRect.sizeDelta = barSize;

            // Dark background slot
            GameObject bgObj = CreateUiObject("Background", barRoot.transform);
            StretchFull(bgObj.GetComponent<RectTransform>(), 3f);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.06f, 0.07f, 0.92f);

            // Optional delayed trail image (for Health)
            trailImage = null;
            if (trailColor.a > 0.01f)
            {
                GameObject trailObj = CreateUiObject("TrailFill", barRoot.transform);
                StretchFull(trailObj.GetComponent<RectTransform>(), 4f);
                trailImage = trailObj.AddComponent<Image>();
                trailImage.sprite = fillSprite;
                trailImage.type = Image.Type.Filled;
                trailImage.fillMethod = Image.FillMethod.Horizontal;
                trailImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                trailImage.color = trailColor;
            }

            // Main fill image
            GameObject fillObj = CreateUiObject("Fill", barRoot.transform);
            StretchFull(fillObj.GetComponent<RectTransform>(), 4f);
            fillImage = fillObj.AddComponent<Image>();
            fillImage.sprite = fillSprite;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.color = fillColor;

            // Ornate gold/bronze frame overlay
            GameObject frameObj = CreateUiObject("OrnateFrame", barRoot.transform);
            StretchFull(frameObj.GetComponent<RectTransform>(), 0f);
            Image frameImg = frameObj.AddComponent<Image>();
            frameImg.sprite = frameSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = frameColor;

            // Diamond crest on the left end of the bar
            float crestSize = barSize.y + 10f;
            GameObject crestObj = CreateUiObject("Crest", barRoot.transform);
            RectTransform crestRect = crestObj.GetComponent<RectTransform>();
            crestRect.anchorMin = new Vector2(0f, 0.5f);
            crestRect.anchorMax = new Vector2(0f, 0.5f);
            crestRect.pivot = new Vector2(0.5f, 0.5f);
            crestRect.anchoredPosition = new Vector2(-4f, 0f);
            crestRect.sizeDelta = new Vector2(crestSize, crestSize);
            Image crestImg = crestObj.AddComponent<Image>();
            crestImg.sprite = crestSprite;
            crestImg.color = crestColor;

            // Crest label (HP / MP)
            GameObject labelObj = CreateUiObject("Label", crestObj.transform);
            StretchFull(labelObj.GetComponent<RectTransform>(), 0f);
            Text labelText = labelObj.AddComponent<Text>();
            labelText.font = font;
            labelText.text = label;
            labelText.fontSize = 11;
            labelText.fontStyle = FontStyle.Bold;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = new Color(1f, 0.96f, 0.85f, 1f);
            AddTextOutline(labelObj);

            // Numeric value text centered inside bar
            GameObject valObj = CreateUiObject("ValueText", barRoot.transform);
            StretchFull(valObj.GetComponent<RectTransform>(), 4f);
            valueText = valObj.AddComponent<Text>();
            valueText.font = font;
            valueText.text = "100 / 100";
            valueText.fontSize = barSize.y >= 26f ? 15 : 13;
            valueText.fontStyle = FontStyle.Bold;
            valueText.alignment = TextAnchor.MiddleCenter;
            valueText.color = new Color(0.98f, 0.95f, 0.88f, 1f);
            AddTextOutline(valObj);
        }

        public static void EnsureFantasySpritesExist()
        {
            if (!AssetDatabase.IsValidFolder("Assets/UI"))
            {
                AssetDatabase.CreateFolder("Assets", "UI");
            }
            if (!AssetDatabase.IsValidFolder(HudFolder))
            {
                AssetDatabase.CreateFolder("Assets/UI", "FantasyHUD");
            }

            bool importedAny = false;
            if (!File.Exists(FrameSpritePath))
            {
                WriteFramePng(FrameSpritePath);
                importedAny = true;
            }
            if (!File.Exists(FillSpritePath))
            {
                WriteFillPng(FillSpritePath);
                importedAny = true;
            }
            if (!File.Exists(CrestSpritePath))
            {
                WriteCrestPng(CrestSpritePath);
                importedAny = true;
            }
            if (!File.Exists(StaminaArcSpritePath))
            {
                WriteStaminaArcPng(StaminaArcSpritePath);
                importedAny = true;
            }

            if (importedAny)
            {
                AssetDatabase.Refresh();
            }

            ConfigureSpriteImporter(FrameSpritePath, new Vector4(12f, 12f, 12f, 12f));
            ConfigureSpriteImporter(FillSpritePath, Vector4.zero);
            ConfigureSpriteImporter(CrestSpritePath, Vector4.zero);
            ConfigureSpriteImporter(StaminaArcSpritePath, Vector4.zero);
        }

        private static void ConfigureSpriteImporter(string path, Vector4 border)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void WriteFramePng(string path)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color transparent = new Color(0f, 0f, 0f, 0f);
            Color outerDark = new Color(0.18f, 0.12f, 0.05f, 1f);
            Color goldBright = new Color(0.95f, 0.82f, 0.45f, 1f);
            Color goldMid = new Color(0.76f, 0.58f, 0.24f, 1f);
            Color goldShadow = new Color(0.42f, 0.30f, 0.12f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int edge = Mathf.Min(dx, dy);

                    // Cut 2px corners for octagonal medieval look
                    if (dx + dy < 3)
                    {
                        tex.SetPixel(x, y, transparent);
                        continue;
                    }

                    if (edge == 0 || edge == 5)
                    {
                        tex.SetPixel(x, y, outerDark);
                    }
                    else if (edge >= 1 && edge <= 4)
                    {
                        bool topLeftHighlight = (y > size - 6 || x < 5);
                        Color c = topLeftHighlight ? goldBright : (edge <= 2 ? goldMid : goldShadow);
                        // Corner rivet highlight
                        if (dx < 8 && dy < 8)
                        {
                            c = Color.Lerp(c, goldBright, 0.45f);
                        }
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void WriteFillPng(string path)
        {
            const int width = 64;
            const int height = 32;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                // Glossy top-half highlight + darker bottom edge for gem/liquid depth
                float shade;
                if (t > 0.65f)
                {
                    shade = Mathf.Lerp(0.92f, 1.0f, (t - 0.65f) / 0.35f);
                }
                else if (t > 0.45f)
                {
                    shade = Mathf.Lerp(0.84f, 0.92f, (t - 0.45f) / 0.20f);
                }
                else
                {
                    shade = Mathf.Lerp(0.58f, 0.84f, t / 0.45f);
                }

                Color c = new Color(shade, shade, shade, 1f);
                for (int x = 0; x < width; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void WriteCrestPng(string path)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float manhattan = (Mathf.Abs(x - half) + Mathf.Abs(y - half)) / half;
                    if (manhattan > 0.98f)
                    {
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    }
                    else if (manhattan > 0.88f)
                    {
                        tex.SetPixel(x, y, new Color(0.20f, 0.14f, 0.06f, 1f));
                    }
                    else if (manhattan > 0.70f)
                    {
                        tex.SetPixel(x, y, new Color(0.92f, 0.76f, 0.36f, 1f));
                    }
                    else
                    {
                        float highlight = Mathf.Clamp01(0.75f + (y - half) / size * 0.5f);
                        tex.SetPixel(x, y, new Color(highlight, highlight, highlight, 1f));
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void WriteStaminaArcPng(string path)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            float outerRadius = half - 4f;
            float innerRadius = outerRadius - 12f;
            float startDeg = 15f;
            float endDeg = 135f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Clockwise angle from top (+Y) in [0, 360)
                    float angleDeg = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    if (angleDeg < 0f) angleDeg += 360f;

                    float radialAlpha = Mathf.Clamp01(dist - innerRadius) * Mathf.Clamp01(outerRadius - dist);
                    float angleAlpha = Mathf.Clamp01((angleDeg - startDeg) * 0.5f) * Mathf.Clamp01((endDeg - angleDeg) * 0.5f);
                    float alpha = Mathf.Clamp01(radialAlpha * angleAlpha);

                    float midRadius = (innerRadius + outerRadius) * 0.5f;
                    float highlight = 1f - Mathf.Clamp01(Mathf.Abs(dist - midRadius) / ((outerRadius - innerRadius) * 0.6f)) * 0.22f;
                    tex.SetPixel(x, y, new Color(highlight, highlight, highlight, alpha));
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void StretchFull(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void AddTextOutline(GameObject textObj)
        {
            Outline outline = textObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }
    }
}
