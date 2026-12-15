using MedievalSimulator.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Updates the fantasy-styled Health and Mana bars at the top-right corner of the screen.
    /// </summary>
    public class PlayerHudUI : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private ThirdPersonPlayerController playerController;

        [Header("Health Bar")]
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image healthTrailImage;
        [SerializeField] private Text healthValueText;

        [Header("Mana Bar")]
        [SerializeField] private Image manaFillImage;
        [SerializeField] private Text manaValueText;

        [Header("Stamina Arc")]
        [SerializeField] private CanvasGroup staminaGroup;
        [SerializeField] private Image staminaFillImage;
        [SerializeField] private float staminaArcStartRatio = 15f / 360f;
        [SerializeField] private float staminaArcEndRatio = 135f / 360f;
        [SerializeField] private float staminaFadeSpeed = 8f;

        [Header("Animation")]
        [SerializeField] private float fillLerpSpeed = 10f;
        [SerializeField] private float trailLerpSpeed = 3.5f;

        [Header("Gold HUD")]
        [SerializeField] private Sprite goldCoinSprite;

        private float _displayedHealthRatio = 1f;
        private float _displayedTrailRatio = 1f;
        private float _displayedManaRatio = 1f;
        private float _displayedStaminaRatio = 1f;

        private static PlayerHudUI _instance;
        private static int _goldCount;
        private Text _goldValueText;
        private RectTransform _goldBadgeRect;
        private float _goldPunchScale = 1f;
        private RectTransform _lockOnReticleRect;
        private Image _lockOnReticleImage;
        private Color _staminaDefaultColor = new Color(0.24f, 0.82f, 0.42f, 1f);

        public static int CurrentGold => _goldCount;

        private void EnsureLockOnReticleExists()
        {
            if (_lockOnReticleRect != null) return;

            GameObject reticleObj = new GameObject("LockOnReticle");
            reticleObj.transform.SetParent(transform, false);
            _lockOnReticleRect = reticleObj.AddComponent<RectTransform>();
            _lockOnReticleRect.sizeDelta = new Vector2(26f, 26f);

            _lockOnReticleImage = reticleObj.AddComponent<Image>();
            _lockOnReticleImage.color = new Color(0.96f, 0.78f, 0.28f, 0.92f);
            _lockOnReticleImage.raycastTarget = false;
            reticleObj.SetActive(false);
        }

        private void UpdateLockOnReticle()
        {
            if (_lockOnReticleRect == null) return;

            if (playerController == null || !playerController.IsLockedOn || Camera.main == null)
            {
                if (_lockOnReticleRect.gameObject.activeSelf)
                {
                    _lockOnReticleRect.gameObject.SetActive(false);
                }
                return;
            }

            Vector3 worldPos = playerController.LockedTarget.transform.position + Vector3.up * 1.4f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f)
            {
                _lockOnReticleRect.gameObject.SetActive(false);
                return;
            }

            if (!_lockOnReticleRect.gameObject.activeSelf)
            {
                _lockOnReticleRect.gameObject.SetActive(true);
            }
            _lockOnReticleRect.position = new Vector3(screenPos.x, screenPos.y, 0f);
            _lockOnReticleRect.Rotate(0f, 0f, 90f * Time.deltaTime);
        }

        public static void AddGold(int amount)
        {
            if (amount <= 0) return;
            _goldCount += amount;
            if (_instance != null)
            {
                _instance.RefreshGoldDisplay(triggerPunch: true);
            }
        }

        private void Start()
        {
            _instance = this;
            _goldCount = 0;
            ResolvePlayerHealth();
            EnsureStaminaArcExists();
            EnsureMinimapExists();
            EnsureInventoryExists();
            EnsureWorldMapExists();
            EnsureGoldHudExists();
            EnsureLockOnReticleExists();
            SyncImmediately();
        }

        private void EnsureWorldMapExists()
        {
            WorldMapUI worldMap = GetComponent<WorldMapUI>();
            if (worldMap == null)
            {
                worldMap = gameObject.AddComponent<WorldMapUI>();
            }
            worldMap.InitializeIfNeeded();
        }

        private void EnsureInventoryExists()
        {
            InventoryUI inventory = GetComponent<InventoryUI>();
            if (inventory == null)
            {
                inventory = gameObject.AddComponent<InventoryUI>();
            }
            inventory.InitializeIfNeeded();
        }

        private void EnsureMinimapExists()
        {
            MinimapController minimap = GetComponent<MinimapController>();
            if (minimap == null)
            {
                minimap = gameObject.AddComponent<MinimapController>();
            }
            minimap.InitializeIfNeeded();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (WorldMapUI.IsWorldMapOpen)
                {
                    WorldMapUI worldMap = GetComponent<WorldMapUI>();
                    if (worldMap != null)
                    {
                        worldMap.SetWorldMapOpen(false);
                    }
                    return;
                }

                if (InventoryUI.IsInventoryOpen)
                {
                    InventoryUI inventory = GetComponent<InventoryUI>();
                    if (inventory != null)
                    {
                        inventory.SetInventoryOpen(false);
                    }
                    return;
                }

                if (playerHealth == null || !playerHealth.IsDead)
                {
                    SceneFlowManager.TogglePauseMenu();
                }
            }

            if (playerHealth == null)
            {
                ResolvePlayerHealth();
                if (playerHealth == null) return;
            }

            float targetHealthRatio = playerHealth.MaxHealth > 0f
                ? Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth)
                : 0f;

            float targetManaRatio = playerHealth.MaxMana > 0f
                ? Mathf.Clamp01(playerHealth.CurrentMana / playerHealth.MaxMana)
                : 0f;

            _displayedHealthRatio = Mathf.Lerp(_displayedHealthRatio, targetHealthRatio, fillLerpSpeed * Time.deltaTime);
            _displayedManaRatio = Mathf.Lerp(_displayedManaRatio, targetManaRatio, fillLerpSpeed * Time.deltaTime);

            if (targetHealthRatio < _displayedTrailRatio)
            {
                _displayedTrailRatio = Mathf.Lerp(_displayedTrailRatio, targetHealthRatio, trailLerpSpeed * Time.deltaTime);
            }
            else
            {
                _displayedTrailRatio = _displayedHealthRatio;
            }

            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = _displayedHealthRatio;
            }

            if (healthTrailImage != null)
            {
                healthTrailImage.fillAmount = _displayedTrailRatio;
            }

            if (manaFillImage != null)
            {
                manaFillImage.fillAmount = _displayedManaRatio;
            }

            if (healthValueText != null)
            {
                healthValueText.text = $"{Mathf.CeilToInt(playerHealth.CurrentHealth)} / {Mathf.CeilToInt(playerHealth.MaxHealth)}";
            }

            if (manaValueText != null)
            {
                manaValueText.text = $"{Mathf.CeilToInt(playerHealth.CurrentMana)} / {Mathf.CeilToInt(playerHealth.MaxMana)}";
            }

            if (staminaFillImage != null)
            {
                bool insufficientFlash = Time.time - playerHealth.LastInsufficientStaminaTime < 0.35f;
                staminaFillImage.color = insufficientFlash
                    ? new Color(0.95f, 0.22f, 0.22f, 1f)
                    : _staminaDefaultColor;
            }

            UpdateLockOnReticle();

            UpdateStaminaArc();
            UpdateGoldPunchAnimation();
        }

        private void UpdateGoldPunchAnimation()
        {
            if (_goldBadgeRect == null) return;
            if (_goldPunchScale > 1.001f)
            {
                _goldPunchScale = Mathf.Lerp(_goldPunchScale, 1f, 10f * Time.deltaTime);
                _goldBadgeRect.localScale = Vector3.one * _goldPunchScale;
            }
            else if (_goldBadgeRect.localScale != Vector3.one)
            {
                _goldBadgeRect.localScale = Vector3.one;
            }
        }

        private void RefreshGoldDisplay(bool triggerPunch)
        {
            if (_goldValueText != null)
            {
                _goldValueText.text = _goldCount.ToString();
            }
            if (triggerPunch)
            {
                _goldPunchScale = 1.22f;
            }
        }

        private void EnsureGoldHudExists()
        {
            if (_goldValueText != null) return;

            GameObject badgeObj = new GameObject("GoldHudBadge");
            badgeObj.transform.SetParent(transform, false);
            _goldBadgeRect = badgeObj.AddComponent<RectTransform>();
            _goldBadgeRect.anchorMin = new Vector2(0.5f, 1f);
            _goldBadgeRect.anchorMax = new Vector2(0.5f, 1f);
            _goldBadgeRect.pivot = new Vector2(0.5f, 1f);
            _goldBadgeRect.anchoredPosition = new Vector2(0f, -20f);
            _goldBadgeRect.sizeDelta = new Vector2(164f, 44f);

            // Gold outer border
            Image borderImg = badgeObj.AddComponent<Image>();
            borderImg.color = new Color(0.92f, 0.75f, 0.30f, 0.98f);

            // Dark fantasy backing
            GameObject bgObj = new GameObject("InnerBg");
            bgObj.transform.SetParent(badgeObj.transform, false);
            RectTransform bgRect = bgObj.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(3f, 3f);
            bgRect.offsetMax = new Vector2(-3f, -3f);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.11f, 0.08f, 0.07f, 0.94f);

            // Gold coin icon on the left
            GameObject iconObj = new GameObject("CoinIcon");
            iconObj.transform.SetParent(badgeObj.transform, false);
            RectTransform iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(12f, 0f);
            iconRect.sizeDelta = new Vector2(26f, 26f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.sprite = ResolveGoldCoinSprite();

            // Gold count text
            GameObject textObj = new GameObject("GoldText");
            textObj.transform.SetParent(badgeObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(44f, 0f);
            textRect.offsetMax = new Vector2(-12f, 0f);
            _goldValueText = textObj.AddComponent<Text>();
            _goldValueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _goldValueText.text = _goldCount.ToString();
            _goldValueText.fontSize = 22;
            _goldValueText.fontStyle = FontStyle.Bold;
            _goldValueText.alignment = TextAnchor.MiddleCenter;
            _goldValueText.color = new Color(1f, 0.88f, 0.36f, 1f);
            Outline outline = textObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }

        private Sprite ResolveGoldCoinSprite()
        {
            if (goldCoinSprite != null) return goldCoinSprite;

#if UNITY_EDITOR
            goldCoinSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/items/coin.webp (1).png");
            if (goldCoinSprite == null)
            {
                Texture2D tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/items/coin.webp (1).png");
                if (tex != null)
                {
                    goldCoinSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }
            }
            if (goldCoinSprite != null) return goldCoinSprite;
#endif
            return CreateCoinIconSprite(48);
        }

        private static Sprite CreateCoinIconSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            float outer = half - 1f;
            float inner = outer - 4f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    if (dist > outer)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (dist > inner)
                    {
                        tex.SetPixel(x, y, new Color(0.68f, 0.48f, 0.12f, 1f));
                    }
                    else
                    {
                        float gloss = (y > half || x < half) ? 1f : 0.86f;
                        tex.SetPixel(x, y, new Color(1f * gloss, 0.82f * gloss, 0.18f * gloss, 1f));
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        private void UpdateStaminaArc()
        {
            if (staminaFillImage == null && staminaGroup == null) return;

            float targetStaminaRatio = playerHealth.MaxStamina > 0f
                ? Mathf.Clamp01(playerHealth.CurrentStamina / playerHealth.MaxStamina)
                : 0f;

            _displayedStaminaRatio = Mathf.Lerp(_displayedStaminaRatio, targetStaminaRatio, fillLerpSpeed * Time.deltaTime);

            if (staminaFillImage != null)
            {
                staminaFillImage.fillAmount = _displayedStaminaRatio <= 0.002f
                    ? 0f
                    : Mathf.Lerp(staminaArcStartRatio, staminaArcEndRatio, _displayedStaminaRatio);
            }

            if (staminaGroup != null)
            {
                bool isSprinting = playerController != null && playerController.IsSprinting;
                bool shouldShow = !playerHealth.IsDead && (isSprinting || targetStaminaRatio < 0.995f);
                float targetAlpha = shouldShow ? 1f : 0f;
                staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, targetAlpha, staminaFadeSpeed * Time.deltaTime);
            }
        }

        private void ResolvePlayerHealth()
        {
            if (playerHealth == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj == null)
                {
                    playerObj = GameObject.Find("Player");
                }

                if (playerObj != null)
                {
                    playerHealth = playerObj.GetComponent<PlayerHealth>();
                }
            }

            if (playerHealth != null && playerController == null)
            {
                playerController = playerHealth.GetComponent<ThirdPersonPlayerController>();
            }
        }

        private void EnsureStaminaArcExists()
        {
            if (staminaGroup != null && staminaFillImage != null) return;

            Sprite arcSprite = CreateRuntimeStaminaArcSprite();

            GameObject staminaRoot = new GameObject("StaminaArc");
            staminaRoot.transform.SetParent(transform, false);
            RectTransform staminaRect = staminaRoot.AddComponent<RectTransform>();
            staminaRect.anchorMin = new Vector2(0.5f, 0.5f);
            staminaRect.anchorMax = new Vector2(0.5f, 0.5f);
            staminaRect.pivot = new Vector2(0.5f, 0.5f);
            staminaRect.anchoredPosition = new Vector2(115f, -10f);
            staminaRect.sizeDelta = new Vector2(104f, 104f);

            staminaGroup = staminaRoot.AddComponent<CanvasGroup>();
            staminaGroup.alpha = 0f;

            GameObject bgObj = new GameObject("StaminaBg");
            bgObj.transform.SetParent(staminaRoot.transform, false);
            RectTransform bgRect = bgObj.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = arcSprite;
            bgImg.color = new Color(0.10f, 0.08f, 0.06f, 0.72f);

            GameObject fillObj = new GameObject("StaminaFill");
            fillObj.transform.SetParent(staminaRoot.transform, false);
            RectTransform fillRect = fillObj.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            staminaFillImage = fillObj.AddComponent<Image>();
            staminaFillImage.sprite = arcSprite;
            staminaFillImage.type = Image.Type.Filled;
            staminaFillImage.fillMethod = Image.FillMethod.Radial360;
            staminaFillImage.fillOrigin = (int)Image.Origin360.Top;
            staminaFillImage.fillClockwise = true;
            staminaFillImage.fillAmount = staminaArcEndRatio;
            staminaFillImage.color = new Color(1.00f, 0.55f, 0.10f, 1f);
        }

        private static Sprite CreateRuntimeStaminaArcSprite()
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
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        private void SyncImmediately()
        {
            if (playerHealth == null) return;

            _displayedHealthRatio = playerHealth.MaxHealth > 0f
                ? Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth)
                : 0f;
            _displayedTrailRatio = _displayedHealthRatio;
            _displayedManaRatio = playerHealth.MaxMana > 0f
                ? Mathf.Clamp01(playerHealth.CurrentMana / playerHealth.MaxMana)
                : 0f;
            _displayedStaminaRatio = playerHealth.MaxStamina > 0f
                ? Mathf.Clamp01(playerHealth.CurrentStamina / playerHealth.MaxStamina)
                : 0f;

            if (healthFillImage != null) healthFillImage.fillAmount = _displayedHealthRatio;
            if (healthTrailImage != null) healthTrailImage.fillAmount = _displayedTrailRatio;
            if (manaFillImage != null) manaFillImage.fillAmount = _displayedManaRatio;
            if (staminaFillImage != null)
            {
                staminaFillImage.fillAmount = Mathf.Lerp(staminaArcStartRatio, staminaArcEndRatio, _displayedStaminaRatio);
            }
            if (staminaGroup != null)
            {
                staminaGroup.alpha = 0f;
            }
        }
    }
}
