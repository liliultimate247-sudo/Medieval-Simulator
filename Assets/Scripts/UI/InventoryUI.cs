using System.Collections.Generic;
using MedievalSimulator.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Displays a large fantasy backpack icon, a 5-slot bottom-center quickbar,
    /// and a 3D Fantasy character + beveled item-grid inventory interface with drag-and-drop.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        public static bool IsInventoryOpen { get; private set; }

        [Header("Backpack & Item Icons")]
        [SerializeField] private Sprite bagIconSprite;
        [SerializeField] private Sprite healthPotionSprite;
        [SerializeField] private Sprite manaPotionSprite;
        [SerializeField] private Vector2 iconAnchoredPosition = new Vector2(-266f, 31f);
        [SerializeField] private Vector2 iconSize = new Vector2(72f, 72f);

        [Header("Grid Layout")]
        [SerializeField] private int columns = 9;
        [SerializeField] private int storageRows = 3;
        [SerializeField] private float slotSize = 76f;
        [SerializeField] private float slotSpacing = 9f;

        [Header("Bottom Quickbar (5 Slots)")]
        [SerializeField] private int quickbarCount = 5;
        [SerializeField] private float quickbarSlotSize = 72f;
        [SerializeField] private float quickbarSpacing = 10f;

        private GameObject _inventoryPanel;
        private SlotData[] _slots;
        private int _backpackSlotCount;
        private int _selectedSlotIndex = -1;
        private int _draggingSlotIndex = -1;
        private Image _dragGhostImage;
        private RectTransform _dragGhostRect;
        private Text _selectedInfoText;
        private Text _statsSummaryText;
        private Camera _previewCamera;
        private RenderTexture _previewTexture;
        private Transform _playerTransform;
        private PlayerHealth _playerHealth;
        private Sprite _bevelSlotSprite;
        private Sprite _potionIconSprite;
        private Sprite _breadIconSprite;
        private bool _initialized;

        private struct SlotData
        {
            public string itemName;
            public int count;
            public Color itemColor;
            public Sprite itemSprite;
            public RectTransform slotRect;
            public Image borderImage;
            public Image itemImage;
            public Text countText;
        }

        private void Start()
        {
            InitializeIfNeeded();
        }

        private void Update()
        {
            if (!_initialized || Keyboard.current == null) return;
            if (SceneFlowManager.IsPauseMenuOpen) return;

            if (Keyboard.current.bKey.wasPressedThisFrame || Keyboard.current.iKey.wasPressedThisFrame || Keyboard.current.tabKey.wasPressedThisFrame)
            {
                ToggleInventory();
            }

            if (IsInventoryOpen)
            {
                UpdatePreviewCamera();
                UpdateStatsSummary();
            }
            else
            {
                HandleQuickbarHotkeys();
            }
        }

        private void OnDestroy()
        {
            if (IsInventoryOpen)
            {
                IsInventoryOpen = false;
            }

            if (_previewTexture != null)
            {
                _previewTexture.Release();
                Destroy(_previewTexture);
            }

            if (_previewCamera != null)
            {
                Destroy(_previewCamera.gameObject);
            }
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;
            IsInventoryOpen = false;

            EnsureEventSystemExists();
            ResolvePlayerReferences();
            ResolveBagSprite();
            _bevelSlotSprite = Create3DBevelSlotSprite(64);
            _potionIconSprite = healthPotionSprite != null ? healthPotionSprite : CreatePotionSprite(64);
            _breadIconSprite = CreateBreadSprite(64);

            int totalRows = storageRows + 1;
            _backpackSlotCount = columns * totalRows;
            _slots = new SlotData[_backpackSlotCount + quickbarCount];

            CreatePreviewCamera();
            CreateBackpackButton();
            CreateBottomQuickbar();
            Create3DFantasyInventoryPanel();
            CreateDragGhost();
            SeedStarterItems();
        }

        public void ToggleInventory()
        {
            SetInventoryOpen(!IsInventoryOpen);
        }

        public void SetInventoryOpen(bool open)
        {
            IsInventoryOpen = open;
            if (_inventoryPanel != null)
            {
                _inventoryPanel.SetActive(open);
            }

            if (_previewCamera != null)
            {
                _previewCamera.enabled = open;
            }

            if (open)
            {
                UpdatePreviewCamera();
                UpdateStatsSummary();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                _selectedSlotIndex = -1;
                CancelDrag();
                RefreshAllSlotVisuals();
                if (!SceneFlowManager.IsPauseMenuOpen)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        private void HandleQuickbarHotkeys()
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame) TryUseItemInSlot(_backpackSlotCount + 0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) TryUseItemInSlot(_backpackSlotCount + 1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame) TryUseItemInSlot(_backpackSlotCount + 2);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame) TryUseItemInSlot(_backpackSlotCount + 3);
            else if (Keyboard.current.digit5Key.wasPressedThisFrame) TryUseItemInSlot(_backpackSlotCount + 4);
        }

        private void ResolvePlayerReferences()
        {
            if (_playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj == null) playerObj = GameObject.Find("Player");
                if (playerObj != null)
                {
                    _playerTransform = playerObj.transform;
                    _playerHealth = playerObj.GetComponent<PlayerHealth>();
                }
            }
        }

        private void ResolveBagSprite()
        {
            if (bagIconSprite == null)
            {
                bagIconSprite = LoadItemSprite("Assets/items/bag.jpg");
            }
            if (healthPotionSprite == null)
            {
                healthPotionSprite = LoadItemSprite("Assets/items/healing potion.png");
            }
            if (manaPotionSprite == null)
            {
                manaPotionSprite = LoadItemSprite("Assets/items/mana.png");
            }
        }

        private static Sprite LoadItemSprite(string assetPath)
        {
#if UNITY_EDITOR
            Sprite s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (s != null) return s;

            Texture2D tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (tex != null)
            {
                return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
#endif
            return null;
        }

        private void CreatePreviewCamera()
        {
            _previewTexture = new RenderTexture(320, 350, 16, RenderTextureFormat.ARGB32)
            {
                name = "Inventory3DPreviewRT"
            };
            _previewTexture.Create();

            GameObject camObj = new GameObject("InventoryPreviewCamera");
            _previewCamera = camObj.AddComponent<Camera>();
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = new Color(0.08f, 0.06f, 0.06f, 1f);
            _previewCamera.fieldOfView = 32f;
            _previewCamera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            _previewCamera.targetTexture = _previewTexture;
            _previewCamera.enabled = false;
        }

        private void UpdatePreviewCamera()
        {
            if (_previewCamera == null) return;
            if (_playerTransform == null)
            {
                ResolvePlayerReferences();
                if (_playerTransform == null) return;
            }

            Vector3 focusPoint = _playerTransform.position + Vector3.up * 0.92f;
            Vector3 forward = _playerTransform.forward;
            _previewCamera.transform.position = focusPoint + forward * 3.85f + Vector3.up * 0.08f;
            _previewCamera.transform.LookAt(focusPoint);
        }

        private void CreateBackpackButton()
        {
            GameObject btnObj = new GameObject("BackpackButton");
            btnObj.transform.SetParent(transform, false);
            RectTransform rect = btnObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = iconAnchoredPosition;
            rect.sizeDelta = iconSize;

            Image frameImg = btnObj.AddComponent<Image>();
            frameImg.sprite = _bevelSlotSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.95f, 0.78f, 0.34f, 1f);

            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(ToggleInventory);

            GameObject innerObj = new GameObject("InnerBg");
            innerObj.transform.SetParent(btnObj.transform, false);
            StretchFull(innerObj.AddComponent<RectTransform>(), 3f);
            Image innerImg = innerObj.AddComponent<Image>();
            innerImg.color = new Color(0.08f, 0.06f, 0.06f, 0.98f);

            GameObject iconObj = new GameObject("BagIcon");
            iconObj.transform.SetParent(btnObj.transform, false);
            StretchFull(iconObj.AddComponent<RectTransform>(), 6f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = bagIconSprite;
            iconImg.preserveAspect = true;
            if (bagIconSprite == null)
            {
                iconImg.color = new Color(0.75f, 0.52f, 0.24f, 1f);
            }

            GameObject keyObj = new GameObject("HotkeyBadge");
            keyObj.transform.SetParent(btnObj.transform, false);
            RectTransform keyRect = keyObj.AddComponent<RectTransform>();
            keyRect.anchorMin = new Vector2(1f, 0f);
            keyRect.anchorMax = new Vector2(1f, 0f);
            keyRect.pivot = new Vector2(1f, 0f);
            keyRect.anchoredPosition = new Vector2(-4f, 3f);
            keyRect.sizeDelta = new Vector2(22f, 18f);
            Image keyBg = keyObj.AddComponent<Image>();
            keyBg.color = new Color(0.14f, 0.09f, 0.06f, 0.92f);

            Text keyText = CreateTextChild("KeyText", keyObj.transform, "B", 13, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.62f, 1f));
            AddOutline(keyText.gameObject);
        }

        private void CreateBottomQuickbar()
        {
            float barWidth = quickbarCount * quickbarSlotSize + (quickbarCount - 1) * quickbarSpacing + 20f;
            float barHeight = quickbarSlotSize + 18f;

            GameObject quickbarObj = new GameObject("BottomQuickbar");
            quickbarObj.transform.SetParent(transform, false);
            RectTransform barRect = quickbarObj.AddComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 22f);
            barRect.sizeDelta = new Vector2(barWidth, barHeight);

            Image frameImg = quickbarObj.AddComponent<Image>();
            frameImg.sprite = _bevelSlotSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = new Color(0.88f, 0.72f, 0.32f, 0.98f);

            GameObject bgObj = new GameObject("QuickbarBg");
            bgObj.transform.SetParent(quickbarObj.transform, false);
            StretchFull(bgObj.AddComponent<RectTransform>(), 4f);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.10f, 0.08f, 0.07f, 0.90f);

            float contentWidth = quickbarCount * quickbarSlotSize + (quickbarCount - 1) * quickbarSpacing;
            float startX = -contentWidth * 0.5f + quickbarSlotSize * 0.5f;

            for (int i = 0; i < quickbarCount; i++)
            {
                int slotIndex = _backpackSlotCount + i;
                float x = startX + i * (quickbarSlotSize + quickbarSpacing);
                CreateSlot(slotIndex, quickbarObj.transform, new Vector2(x, 0f), quickbarSlotSize, (i + 1).ToString());
            }
        }

        private void Create3DFantasyInventoryPanel()
        {
            int totalRows = storageRows + 1;
            float gridWidth = columns * slotSize + (columns - 1) * slotSpacing;
            float hotbarGap = 20f;
            float gridHeight = totalRows * slotSize + (totalRows - 1) * slotSpacing + hotbarGap;
            float previewWidth = 310f;
            float panelWidth = previewWidth + gridWidth + 92f;
            float panelHeight = Mathf.Max(gridHeight + 140f, 500f);

            _inventoryPanel = new GameObject("BackpackInventoryPanel");
            _inventoryPanel.transform.SetParent(transform, false);
            RectTransform panelRect = _inventoryPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = new Vector2(0f, 28f);
            panelRect.sizeDelta = new Vector2(panelWidth, panelHeight);

            Image outerBorder = _inventoryPanel.AddComponent<Image>();
            outerBorder.sprite = _bevelSlotSprite;
            outerBorder.type = Image.Type.Sliced;
            outerBorder.color = new Color(0.92f, 0.74f, 0.34f, 1f);

            GameObject innerPanel = new GameObject("InnerPanel");
            innerPanel.transform.SetParent(_inventoryPanel.transform, false);
            StretchFull(innerPanel.AddComponent<RectTransform>(), 6f);
            Image innerImg = innerPanel.AddComponent<Image>();
            innerImg.color = new Color(0.11f, 0.08f, 0.07f, 0.97f);

            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(innerPanel.transform, false);
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -12f);
            titleRect.sizeDelta = new Vector2(-44f, 38f);
            Text titleText = titleObj.AddComponent<Text>();
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.text = "ADVENTURER'S BACKPACK";
            titleText.fontSize = 26;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.color = new Color(0.98f, 0.85f, 0.48f, 1f);
            AddOutline(titleObj);

            GameObject divider = new GameObject("HeaderDivider");
            divider.transform.SetParent(innerPanel.transform, false);
            RectTransform divRect = divider.AddComponent<RectTransform>();
            divRect.anchorMin = new Vector2(0f, 1f);
            divRect.anchorMax = new Vector2(1f, 1f);
            divRect.pivot = new Vector2(0.5f, 1f);
            divRect.anchoredPosition = new Vector2(0f, -52f);
            divRect.sizeDelta = new Vector2(-40f, 2f);
            Image divImg = divider.AddComponent<Image>();
            divImg.color = new Color(0.86f, 0.68f, 0.28f, 0.8f);

            GameObject closeObj = new GameObject("CloseButton");
            closeObj.transform.SetParent(innerPanel.transform, false);
            RectTransform closeRect = closeObj.AddComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-14f, -12f);
            closeRect.sizeDelta = new Vector2(34f, 34f);
            Image closeBg = closeObj.AddComponent<Image>();
            closeBg.color = new Color(0.58f, 0.14f, 0.14f, 1f);
            Button closeBtn = closeObj.AddComponent<Button>();
            closeBtn.onClick.AddListener(() => SetInventoryOpen(false));
            Text closeTxt = CreateTextChild("XText", closeObj.transform, "X", 18, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.80f, 1f));
            AddOutline(closeTxt.gameObject);

            // Left 3D Character Preview Card
            GameObject previewCard = new GameObject("Character3DPreviewCard");
            previewCard.transform.SetParent(innerPanel.transform, false);
            RectTransform previewRect = previewCard.AddComponent<RectTransform>();
            previewRect.anchorMin = new Vector2(0f, 0.5f);
            previewRect.anchorMax = new Vector2(0f, 0.5f);
            previewRect.pivot = new Vector2(0f, 0.5f);
            previewRect.anchoredPosition = new Vector2(20f, -12f);
            previewRect.sizeDelta = new Vector2(previewWidth, panelHeight - 104f);
            Image previewFrame = previewCard.AddComponent<Image>();
            previewFrame.sprite = _bevelSlotSprite;
            previewFrame.type = Image.Type.Sliced;
            previewFrame.color = new Color(0.82f, 0.65f, 0.28f, 1f);

            GameObject previewView = new GameObject("PreviewViewport");
            previewView.transform.SetParent(previewCard.transform, false);
            RectTransform pvRect = previewView.AddComponent<RectTransform>();
            pvRect.anchorMin = Vector2.zero;
            pvRect.anchorMax = Vector2.one;
            pvRect.offsetMin = new Vector2(6f, 64f);
            pvRect.offsetMax = new Vector2(-6f, -6f);
            RawImage previewRaw = previewView.AddComponent<RawImage>();
            previewRaw.texture = _previewTexture;

            GameObject statsBox = new GameObject("StatsBox");
            statsBox.transform.SetParent(previewCard.transform, false);
            RectTransform statsRect = statsBox.AddComponent<RectTransform>();
            statsRect.anchorMin = new Vector2(0f, 0f);
            statsRect.anchorMax = new Vector2(1f, 0f);
            statsRect.pivot = new Vector2(0.5f, 0f);
            statsRect.anchoredPosition = new Vector2(0f, 6f);
            statsRect.sizeDelta = new Vector2(-12f, 54f);
            Image statsBg = statsBox.AddComponent<Image>();
            statsBg.color = new Color(0.08f, 0.06f, 0.05f, 0.96f);

            _statsSummaryText = CreateTextChild("StatsText", statsBox.transform, "HP: 100 | MP: 100\nATK: 40 | STA: 250", 14, TextAnchor.MiddleCenter, new Color(0.96f, 0.88f, 0.68f, 1f));
            AddOutline(_statsSummaryText.gameObject);

            // Right side: 3D beveled Fantasy Item Grid
            float gridOriginX = previewWidth + 46f - panelWidth * 0.5f + gridWidth * 0.5f;
            float startX = gridOriginX - gridWidth * 0.5f + slotSize * 0.5f;
            float startY = panelHeight * 0.5f - 78f - slotSize * 0.5f;

            for (int row = 0; row < totalRows; row++)
            {
                float extraGap = row == storageRows ? hotbarGap : 0f;
                float y = startY - row * (slotSize + slotSpacing) - extraGap;

                for (int col = 0; col < columns; col++)
                {
                    int index = row * columns + col;
                    float x = startX + col * (slotSize + slotSpacing);
                    CreateSlot(index, innerPanel.transform, new Vector2(x, y), slotSize, null);
                }
            }

            GameObject infoObj = new GameObject("SelectedInfo");
            infoObj.transform.SetParent(innerPanel.transform, false);
            RectTransform infoRect = infoObj.AddComponent<RectTransform>();
            infoRect.anchorMin = new Vector2(0f, 0f);
            infoRect.anchorMax = new Vector2(1f, 0f);
            infoRect.pivot = new Vector2(0.5f, 0f);
            infoRect.anchoredPosition = new Vector2(previewWidth * 0.5f + 10f, 12f);
            infoRect.sizeDelta = new Vector2(-(previewWidth + 56f), 26f);
            _selectedInfoText = infoObj.AddComponent<Text>();
            _selectedInfoText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _selectedInfoText.text = "Drag items to the 5 bottom slots or click Health Potion to heal";
            _selectedInfoText.fontSize = 14;
            _selectedInfoText.alignment = TextAnchor.MiddleLeft;
            _selectedInfoText.color = new Color(0.88f, 0.82f, 0.68f, 1f);
            AddOutline(infoObj);

            _inventoryPanel.SetActive(false);
        }

        private void CreateDragGhost()
        {
            GameObject ghostObj = new GameObject("DragGhostIcon");
            ghostObj.transform.SetParent(transform, false);
            _dragGhostRect = ghostObj.AddComponent<RectTransform>();
            _dragGhostRect.sizeDelta = new Vector2(44f, 44f);
            _dragGhostImage = ghostObj.AddComponent<Image>();
            _dragGhostImage.preserveAspect = true;
            _dragGhostImage.raycastTarget = false;
            _dragGhostImage.enabled = false;
        }

        private void CreateSlot(int index, Transform parent, Vector2 pos, float size, string hotkeyLabel)
        {
            GameObject slotObj = new GameObject($"Slot_{index}");
            slotObj.transform.SetParent(parent, false);
            RectTransform rect = slotObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(size, size);

            Image borderImg = slotObj.AddComponent<Image>();
            borderImg.sprite = _bevelSlotSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = new Color(0.52f, 0.42f, 0.25f, 1f);

            Button btn = slotObj.AddComponent<Button>();
            int capturedIndex = index;
            btn.onClick.AddListener(() => OnSlotClicked(capturedIndex));

            GameObject bgObj = new GameObject("SlotBg");
            bgObj.transform.SetParent(slotObj.transform, false);
            StretchFull(bgObj.AddComponent<RectTransform>(), 3f);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.06f, 0.06f, 0.98f);
            bgImg.raycastTarget = false;

            GameObject itemObj = new GameObject("ItemIcon");
            itemObj.transform.SetParent(slotObj.transform, false);
            StretchFull(itemObj.AddComponent<RectTransform>(), 6f);
            Image itemImg = itemObj.AddComponent<Image>();
            itemImg.preserveAspect = true;
            itemImg.raycastTarget = false;
            itemImg.enabled = false;

            if (!string.IsNullOrEmpty(hotkeyLabel))
            {
                GameObject hkObj = new GameObject("Hotkey");
                hkObj.transform.SetParent(slotObj.transform, false);
                RectTransform hkRect = hkObj.AddComponent<RectTransform>();
                hkRect.anchorMin = new Vector2(0f, 1f);
                hkRect.anchorMax = new Vector2(0f, 1f);
                hkRect.pivot = new Vector2(0f, 1f);
                hkRect.anchoredPosition = new Vector2(5f, -3f);
                hkRect.sizeDelta = new Vector2(20f, 16f);
                Text hkText = hkObj.AddComponent<Text>();
                hkText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                hkText.text = hotkeyLabel;
                hkText.fontSize = 11;
                hkText.fontStyle = FontStyle.Bold;
                hkText.alignment = TextAnchor.UpperLeft;
                hkText.color = new Color(0.95f, 0.84f, 0.52f, 0.95f);
                hkText.raycastTarget = false;
                AddOutline(hkObj);
            }

            GameObject countObj = new GameObject("Count");
            countObj.transform.SetParent(slotObj.transform, false);
            RectTransform countRect = countObj.AddComponent<RectTransform>();
            countRect.anchorMin = new Vector2(1f, 0f);
            countRect.anchorMax = new Vector2(1f, 0f);
            countRect.pivot = new Vector2(1f, 0f);
            countRect.anchoredPosition = new Vector2(-4f, 2f);
            countRect.sizeDelta = new Vector2(36f, 18f);
            Text countText = countObj.AddComponent<Text>();
            countText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            countText.fontSize = 15;
            countText.fontStyle = FontStyle.Bold;
            countText.alignment = TextAnchor.LowerRight;
            countText.color = new Color(1f, 0.96f, 0.82f, 1f);
            countText.raycastTarget = false;
            AddOutline(countObj);

            AttachDragEvents(slotObj, capturedIndex);

            _slots[index] = new SlotData
            {
                slotRect = rect,
                borderImage = borderImg,
                itemImage = itemImg,
                countText = countText
            };
        }

        private void AttachDragEvents(GameObject slotObj, int slotIndex)
        {
            EventTrigger trigger = slotObj.AddComponent<EventTrigger>();
            trigger.triggers = new List<EventTrigger.Entry>();

            EventTrigger.Entry beginDrag = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
            beginDrag.callback.AddListener(data => OnBeginSlotDrag(slotIndex, (PointerEventData)data));
            trigger.triggers.Add(beginDrag);

            EventTrigger.Entry drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            drag.callback.AddListener(data => OnSlotDrag((PointerEventData)data));
            trigger.triggers.Add(drag);

            EventTrigger.Entry endDrag = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
            endDrag.callback.AddListener(data => OnEndSlotDrag((PointerEventData)data));
            trigger.triggers.Add(endDrag);
        }

        private void OnBeginSlotDrag(int slotIndex, PointerEventData eventData)
        {
            if (string.IsNullOrEmpty(_slots[slotIndex].itemName)) return;

            _draggingSlotIndex = slotIndex;
            _selectedSlotIndex = -1;
            if (_dragGhostImage != null)
            {
                _dragGhostImage.sprite = _slots[slotIndex].itemSprite;
                _dragGhostImage.color = _slots[slotIndex].itemColor;
                _dragGhostImage.enabled = true;
                _dragGhostRect.SetAsLastSibling();
                _dragGhostRect.position = eventData.position;
            }
        }

        private void OnSlotDrag(PointerEventData eventData)
        {
            if (_draggingSlotIndex == -1 || _dragGhostRect == null) return;
            _dragGhostRect.position = eventData.position;
        }

        private void OnEndSlotDrag(PointerEventData eventData)
        {
            if (_draggingSlotIndex == -1) return;

            int targetIndex = FindSlotUnderPointer(eventData);
            if (targetIndex != -1 && targetIndex != _draggingSlotIndex)
            {
                SwapSlots(_draggingSlotIndex, targetIndex);
            }

            CancelDrag();
            RefreshAllSlotVisuals();
        }

        private void CancelDrag()
        {
            _draggingSlotIndex = -1;
            if (_dragGhostImage != null)
            {
                _dragGhostImage.enabled = false;
            }
        }

        private int FindSlotUnderPointer(PointerEventData eventData)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].slotRect == null || !_slots[i].slotRect.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(_slots[i].slotRect, eventData.position, eventData.pressEventCamera))
                {
                    return i;
                }
            }
            return -1;
        }

        private void OnSlotClicked(int index)
        {
            if (_draggingSlotIndex != -1) return;

            // If clicking a bottom quickbar slot while backpack is closed, use the item immediately
            if (!IsInventoryOpen && index >= _backpackSlotCount)
            {
                TryUseItemInSlot(index);
                return;
            }

            if (_selectedSlotIndex == -1)
            {
                if (!string.IsNullOrEmpty(_slots[index].itemName))
                {
                    if (_slots[index].itemName == "Health Potion" && TryUseItemInSlot(index))
                    {
                        return;
                    }
                    _selectedSlotIndex = index;
                }
            }
            else if (_selectedSlotIndex == index)
            {
                _selectedSlotIndex = -1;
            }
            else
            {
                SwapSlots(_selectedSlotIndex, index);
                _selectedSlotIndex = -1;
            }

            RefreshAllSlotVisuals();
        }

        private void SwapSlots(int a, int b)
        {
            SlotData temp = _slots[a];
            _slots[a].itemName = _slots[b].itemName;
            _slots[a].count = _slots[b].count;
            _slots[a].itemColor = _slots[b].itemColor;
            _slots[a].itemSprite = _slots[b].itemSprite;

            _slots[b].itemName = temp.itemName;
            _slots[b].count = temp.count;
            _slots[b].itemColor = temp.itemColor;
            _slots[b].itemSprite = temp.itemSprite;
        }

        private bool TryUseItemInSlot(int index)
        {
            if (index < 0 || index >= _slots.Length || string.IsNullOrEmpty(_slots[index].itemName)) return false;

            if (_playerHealth == null)
            {
                ResolvePlayerReferences();
            }

            if (_playerHealth == null || _playerHealth.IsDead) return false;

            string item = _slots[index].itemName;
            if (item == "Health Potion")
            {
                if (_playerHealth.CurrentHealth >= _playerHealth.MaxHealth)
                {
                    if (_selectedInfoText != null) _selectedInfoText.text = "HP is already full!";
                    return false;
                }
                _playerHealth.Heal(30f);
                ConsumeOneFromSlot(index);
                if (_selectedInfoText != null) _selectedInfoText.text = "Used Health Potion (+30 HP)!";
                return true;
            }

            if (item == "Mana Potion")
            {
                if (_playerHealth.CurrentMana >= _playerHealth.MaxMana)
                {
                    if (_selectedInfoText != null) _selectedInfoText.text = "Mana is already full!";
                    return false;
                }
                _playerHealth.RestoreMana(30f);
                ConsumeOneFromSlot(index);
                if (_selectedInfoText != null) _selectedInfoText.text = "Used Mana Potion (+30 MP)!";
                return true;
            }

            if (item == "Traveler's Bread")
            {
                if (_playerHealth.CurrentHealth >= _playerHealth.MaxHealth)
                {
                    if (_selectedInfoText != null) _selectedInfoText.text = "HP is already full!";
                    return false;
                }
                _playerHealth.Heal(15f);
                ConsumeOneFromSlot(index);
                if (_selectedInfoText != null) _selectedInfoText.text = "Ate Traveler's Bread (+15 HP)!";
                return true;
            }

            return false;
        }

        private void ConsumeOneFromSlot(int index)
        {
            _slots[index].count--;
            if (_slots[index].count <= 0)
            {
                _slots[index].itemName = null;
                _slots[index].count = 0;
                _slots[index].itemSprite = null;
            }

            _selectedSlotIndex = -1;
            RefreshAllSlotVisuals();
            UpdateStatsSummary();
        }

        private void SeedStarterItems()
        {
            Sprite hpSprite = healthPotionSprite != null ? healthPotionSprite : _potionIconSprite;
            Color hpColor = healthPotionSprite != null ? Color.white : new Color(0.92f, 0.20f, 0.24f, 1f);

            Sprite mpSprite = manaPotionSprite != null ? manaPotionSprite : _potionIconSprite;
            Color mpColor = manaPotionSprite != null ? Color.white : new Color(0.24f, 0.60f, 0.98f, 1f);

            SetSlotItem(27, "Health Potion", 3, hpColor, hpSprite);
            SetSlotItem(28, "Mana Potion", 2, mpColor, mpSprite);
            SetSlotItem(29, "Traveler's Bread", 5, new Color(0.92f, 0.72f, 0.36f, 1f), _breadIconSprite);
            RefreshAllSlotVisuals();
        }

        private void SetSlotItem(int index, string itemName, int count, Color color, Sprite sprite)
        {
            if (_slots == null || index < 0 || index >= _slots.Length) return;
            _slots[index].itemName = itemName;
            _slots[index].count = count;
            _slots[index].itemColor = color;
            _slots[index].itemSprite = sprite;
        }

        private void RefreshAllSlotVisuals()
        {
            if (_slots == null) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                bool hasItem = !string.IsNullOrEmpty(_slots[i].itemName) && _slots[i].count > 0;
                _slots[i].itemImage.enabled = hasItem;
                _slots[i].itemImage.sprite = _slots[i].itemSprite;
                _slots[i].itemImage.color = _slots[i].itemColor;
                _slots[i].countText.text = hasItem && _slots[i].count > 1 ? _slots[i].count.ToString() : string.Empty;

                bool isSelected = i == _selectedSlotIndex;
                _slots[i].borderImage.color = isSelected
                    ? new Color(1.00f, 0.88f, 0.38f, 1f)
                    : new Color(0.52f, 0.42f, 0.25f, 1f);
            }

            if (_selectedInfoText != null && _selectedSlotIndex >= 0 && !string.IsNullOrEmpty(_slots[_selectedSlotIndex].itemName))
            {
                _selectedInfoText.text = $"Selected: {_slots[_selectedSlotIndex].itemName} (x{_slots[_selectedSlotIndex].count}) — Click or drag to any slot";
            }
        }

        private void UpdateStatsSummary()
        {
            if (_statsSummaryText == null) return;
            if (_playerHealth == null)
            {
                ResolvePlayerReferences();
                if (_playerHealth == null) return;
            }

            int hp = Mathf.CeilToInt(_playerHealth.CurrentHealth);
            int maxHp = Mathf.CeilToInt(_playerHealth.MaxHealth);
            int mp = Mathf.CeilToInt(_playerHealth.CurrentMana);
            int maxMp = Mathf.CeilToInt(_playerHealth.MaxMana);
            int sta = Mathf.CeilToInt(_playerHealth.CurrentStamina);
            _statsSummaryText.text = $"HP: {hp}/{maxHp}   MP: {mp}/{maxMp}\nSTA: {sta}   ATK: 40";
        }

        private static Sprite Create3DBevelSlotSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int edge = Mathf.Min(dx, dy);

                    if (dx + dy < 3)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    if (edge == 0)
                    {
                        tex.SetPixel(x, y, new Color(0.18f, 0.12f, 0.05f, 1f));
                    }
                    else if (edge <= 4)
                    {
                        bool topLeft = y > size - 6 || x < 5;
                        float shade = topLeft ? 1.0f : 0.48f;
                        tex.SetPixel(x, y, new Color(shade, shade * 0.94f, shade * 0.82f, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10f, 10f, 10f, 10f));
        }

        private static Sprite CreatePotionSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1) - 0.5f) * 2f;
                    bool inBody = Vector2.Distance(new Vector2(x, y), new Vector2(half, size * 0.36f)) <= size * 0.28f;
                    bool inNeck = ny >= 0.58f && ny <= 0.78f && Mathf.Abs(nx) <= 0.20f;
                    bool inCork = ny > 0.78f && ny <= 0.88f && Mathf.Abs(nx) <= 0.25f;

                    if (inBody)
                    {
                        float gloss = (nx < -0.1f && ny > 0.35f) ? 1.0f : 0.82f;
                        tex.SetPixel(x, y, new Color(gloss, gloss, gloss, 1f));
                    }
                    else if (inNeck)
                    {
                        tex.SetPixel(x, y, new Color(0.82f, 0.86f, 0.90f, 0.95f));
                    }
                    else if (inCork)
                    {
                        tex.SetPixel(x, y, new Color(0.65f, 0.45f, 0.25f, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateBreadSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = ((float)y / (size - 1) - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1) - 0.5f) * 2f;
                    float ellipse = (nx * nx) / 0.56f + (ny * ny) / 0.25f;
                    if (ellipse <= 1f)
                    {
                        float shade = ny > 0.1f ? 1f : 0.78f;
                        tex.SetPixel(x, y, new Color(shade, shade, shade, 1f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        private static void EnsureEventSystemExists()
        {
            if (EventSystem.current != null) return;

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private static Text CreateTextChild(string name, Transform parent, string content, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            StretchFull(obj.AddComponent<RectTransform>(), 0f);
            Text text = obj.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = color;
            return text;
        }

        private static void StretchFull(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void AddOutline(GameObject textObj)
        {
            Outline outline = textObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(1f, -1f);
        }
    }
}
