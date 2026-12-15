using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Toggles a full-world Fantasy Map overlay with the M key,
    /// allowing mouse-drag panning, scroll-wheel zooming, and live player/landmark markers.
    /// </summary>
    public class WorldMapUI : MonoBehaviour
    {
        public static bool IsWorldMapOpen { get; private set; }

        [Header("Map Bounds & Camera")]
        [SerializeField] private float defaultOrthoSize = 220f;
        [SerializeField] private float minOrthoSize = 55f;
        [SerializeField] private float maxOrthoSize = 270f;
        [SerializeField] private float zoomSpeed = 0.25f;
        [SerializeField] private float cameraHeight = 140f;

        private GameObject _mapPanel;
        private RectTransform _viewportRect;
        private Camera _worldMapCamera;
        private RenderTexture _mapRenderTexture;
        private Transform _playerTransform;
        private RectTransform _playerMarkerRect;
        private Vector3 _mapFocusWorld;
        private float _currentOrthoSize;
        private bool _isDragging;
        private Vector2 _lastPointerPos;
        private bool _initialized;

        private struct LandmarkMarker
        {
            public Vector3 worldPos;
            public RectTransform rect;
        }

        private LandmarkMarker[] _landmarks;

        private void Start()
        {
            InitializeIfNeeded();
        }

        private void Update()
        {
            if (!_initialized || Keyboard.current == null) return;
            if (SceneFlowManager.IsPauseMenuOpen) return;

            if (Keyboard.current.mKey.wasPressedThisFrame)
            {
                ToggleWorldMap();
            }

            if (IsWorldMapOpen)
            {
                HandleMapPanAndZoom();
                UpdateCameraTransform();
                UpdateMarkers();
            }
        }

        private void OnDestroy()
        {
            if (IsWorldMapOpen)
            {
                IsWorldMapOpen = false;
            }

            if (_mapRenderTexture != null)
            {
                _mapRenderTexture.Release();
                Destroy(_mapRenderTexture);
            }

            if (_worldMapCamera != null)
            {
                Destroy(_worldMapCamera.gameObject);
            }
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;
            IsWorldMapOpen = false;

            ResolvePlayer();
            _currentOrthoSize = defaultOrthoSize;
            float mapSize = GetMapSize();
            _mapFocusWorld = new Vector3(mapSize * 0.5f, 0f, mapSize * 0.5f);

            CreateWorldMapCamera();
            CreateWorldMapUi();
        }

        public void ToggleWorldMap()
        {
            SetWorldMapOpen(!IsWorldMapOpen);
        }

        public void SetWorldMapOpen(bool open)
        {
            if (open && InventoryUI.IsInventoryOpen)
            {
                InventoryUI inv = GetComponent<InventoryUI>();
                if (inv != null) inv.SetInventoryOpen(false);
            }

            IsWorldMapOpen = open;
            _isDragging = false;

            if (_mapPanel != null)
            {
                _mapPanel.SetActive(open);
            }

            if (_worldMapCamera != null)
            {
                _worldMapCamera.enabled = open;
            }

            if (open)
            {
                ResolvePlayer();
                UpdateCameraTransform();
                UpdateMarkers();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (!InventoryUI.IsInventoryOpen && !SceneFlowManager.IsPauseMenuOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HandleMapPanAndZoom()
        {
            if (Mouse.current == null || _viewportRect == null) return;

            Vector2 mousePos = Mouse.current.position.ReadValue();
            bool insideViewport = RectTransformUtility.RectangleContainsScreenPoint(_viewportRect, mousePos, null);

            if (Mouse.current.leftButton.wasPressedThisFrame && insideViewport)
            {
                _isDragging = true;
                _lastPointerPos = mousePos;
            }

            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                _isDragging = false;
            }

            if (_isDragging && Mouse.current.leftButton.isPressed)
            {
                Vector2 deltaPixels = mousePos - _lastPointerPos;
                _lastPointerPos = mousePos;

                float viewportHeight = Mathf.Max(1f, _viewportRect.rect.height);
                float worldUnitsPerPixel = (_currentOrthoSize * 2f) / viewportHeight;

                _mapFocusWorld.x -= deltaPixels.x * worldUnitsPerPixel;
                _mapFocusWorld.z -= deltaPixels.y * worldUnitsPerPixel;
                ClampMapFocus();
            }

            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f && insideViewport)
            {
                _currentOrthoSize = Mathf.Clamp(_currentOrthoSize - scrollY * zoomSpeed, minOrthoSize, maxOrthoSize);
                ClampMapFocus();
            }
        }

        private void ClampMapFocus()
        {
            float mapSize = GetMapSize();
            _mapFocusWorld.x = Mathf.Clamp(_mapFocusWorld.x, 0f, mapSize);
            _mapFocusWorld.z = Mathf.Clamp(_mapFocusWorld.z, 0f, mapSize);
        }

        private void UpdateCameraTransform()
        {
            if (_worldMapCamera == null) return;
            _worldMapCamera.orthographicSize = _currentOrthoSize;
            _worldMapCamera.transform.position = new Vector3(_mapFocusWorld.x, cameraHeight, _mapFocusWorld.z);
            _worldMapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private void UpdateMarkers()
        {
            if (_worldMapCamera == null || _viewportRect == null) return;

            if (_playerTransform == null)
            {
                ResolvePlayer();
            }

            if (_playerMarkerRect != null && _playerTransform != null)
            {
                Vector3 vp = _worldMapCamera.WorldToViewportPoint(_playerTransform.position);
                PositionInViewport(_playerMarkerRect, vp);
                _playerMarkerRect.localRotation = Quaternion.Euler(0f, 0f, -_playerTransform.eulerAngles.y);
            }

            if (_landmarks != null)
            {
                for (int i = 0; i < _landmarks.Length; i++)
                {
                    if (_landmarks[i].rect == null) continue;
                    Vector3 vp = _worldMapCamera.WorldToViewportPoint(_landmarks[i].worldPos);
                    PositionInViewport(_landmarks[i].rect, vp);
                }
            }
        }

        private void PositionInViewport(RectTransform markerRect, Vector3 viewportPoint)
        {
            bool visible = viewportPoint.z > 0f
                && viewportPoint.x >= 0f && viewportPoint.x <= 1f
                && viewportPoint.y >= 0f && viewportPoint.y <= 1f;

            markerRect.gameObject.SetActive(visible);
            if (!visible) return;

            float w = _viewportRect.rect.width;
            float h = _viewportRect.rect.height;
            markerRect.anchoredPosition = new Vector2((viewportPoint.x - 0.5f) * w, (viewportPoint.y - 0.5f) * h);
        }

        private void CreateWorldMapCamera()
        {
            _mapRenderTexture = new RenderTexture(1024, 1024, 16, RenderTextureFormat.ARGB32)
            {
                name = "WorldMapRenderTexture"
            };
            _mapRenderTexture.Create();

            GameObject camObj = new GameObject("WorldMapCamera");
            _worldMapCamera = camObj.AddComponent<Camera>();
            _worldMapCamera.orthographic = true;
            _worldMapCamera.orthographicSize = _currentOrthoSize;
            _worldMapCamera.clearFlags = CameraClearFlags.SolidColor;
            _worldMapCamera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
            _worldMapCamera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            _worldMapCamera.nearClipPlane = 0.5f;
            _worldMapCamera.farClipPlane = 350f;
            _worldMapCamera.depth = -15;
            _worldMapCamera.targetTexture = _mapRenderTexture;
            _worldMapCamera.allowMSAA = false;
            _worldMapCamera.enabled = false;
        }

        private void CreateWorldMapUi()
        {
            _mapPanel = new GameObject("WorldMapPanel");
            _mapPanel.transform.SetParent(transform, false);
            RectTransform panelRect = _mapPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(820f, 740f);

            Image outerBorder = _mapPanel.AddComponent<Image>();
            outerBorder.color = new Color(0.90f, 0.72f, 0.32f, 0.98f);

            GameObject innerPanel = new GameObject("InnerPanel");
            innerPanel.transform.SetParent(_mapPanel.transform, false);
            StretchFull(innerPanel.AddComponent<RectTransform>(), 5f);
            Image innerImg = innerPanel.AddComponent<Image>();
            innerImg.color = new Color(0.10f, 0.08f, 0.07f, 0.97f);

            // Title
            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(innerPanel.transform, false);
            RectTransform titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -10f);
            titleRect.sizeDelta = new Vector2(-40f, 36f);
            Text titleText = titleObj.AddComponent<Text>();
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.text = "WORLD MAP";
            titleText.fontSize = 26;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.color = new Color(0.98f, 0.85f, 0.48f, 1f);
            AddOutline(titleObj);

            // Close button
            GameObject closeObj = new GameObject("CloseButton");
            closeObj.transform.SetParent(innerPanel.transform, false);
            RectTransform closeRect = closeObj.AddComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-12f, -10f);
            closeRect.sizeDelta = new Vector2(34f, 34f);
            Image closeBg = closeObj.AddComponent<Image>();
            closeBg.color = new Color(0.58f, 0.14f, 0.14f, 1f);
            Button closeBtn = closeObj.AddComponent<Button>();
            closeBtn.onClick.AddListener(() => SetWorldMapOpen(false));
            Text closeTxt = CreateText("X", closeObj.transform, "X", 18, TextAnchor.MiddleCenter, Color.white);
            AddOutline(closeTxt.gameObject);

            // Map Viewport (clipped)
            GameObject viewportObj = new GameObject("MapViewport");
            viewportObj.transform.SetParent(innerPanel.transform, false);
            _viewportRect = viewportObj.AddComponent<RectTransform>();
            _viewportRect.anchorMin = Vector2.zero;
            _viewportRect.anchorMax = Vector2.one;
            _viewportRect.offsetMin = new Vector2(18f, 44f);
            _viewportRect.offsetMax = new Vector2(-18f, -54f);
            viewportObj.AddComponent<RectMask2D>();

            RawImage rawMap = viewportObj.AddComponent<RawImage>();
            rawMap.texture = _mapRenderTexture;

            // Landmark labels
            float mapSize = GetMapSize();
            _landmarks = new[]
            {
                CreateLandmarkLabel(viewportObj.transform, "Small Town", new Vector3(mapSize * 0.24f, 0f, mapSize * 0.28f), new Color(0.96f, 0.88f, 0.56f, 1f)),
                CreateLandmarkLabel(viewportObj.transform, "Royal Castle", new Vector3(mapSize * 0.28f, 0f, mapSize * 0.64f), new Color(1.00f, 0.78f, 0.34f, 1f)),
                CreateLandmarkLabel(viewportObj.transform, "Dark Dungeon", new Vector3(mapSize * 0.68f, 0f, mapSize * 0.66f), new Color(0.92f, 0.42f, 0.48f, 1f)),
                CreateLandmarkLabel(viewportObj.transform, "Dark Forest", new Vector3(mapSize * 0.68f, 0f, mapSize * 0.36f), new Color(0.54f, 0.88f, 0.58f, 1f))
            };

            // Player directional marker
            GameObject markerObj = new GameObject("PlayerMapMarker");
            markerObj.transform.SetParent(viewportObj.transform, false);
            _playerMarkerRect = markerObj.AddComponent<RectTransform>();
            _playerMarkerRect.sizeDelta = new Vector2(26f, 26f);
            Image markerImg = markerObj.AddComponent<Image>();
            markerImg.sprite = CreateArrowSprite(64);
            markerImg.raycastTarget = false;

            // Footer instructions
            GameObject hintObj = new GameObject("Hint");
            hintObj.transform.SetParent(innerPanel.transform, false);
            RectTransform hintRect = hintObj.AddComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0f, 0f);
            hintRect.anchorMax = new Vector2(1f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.anchoredPosition = new Vector2(0f, 10f);
            hintRect.sizeDelta = new Vector2(-36f, 24f);
            Text hintText = hintObj.AddComponent<Text>();
            hintText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hintText.text = "Drag with Left Mouse to pan  •  Scroll Wheel to zoom  •  Press M or Esc to close";
            hintText.fontSize = 14;
            hintText.alignment = TextAnchor.MiddleCenter;
            hintText.color = new Color(0.86f, 0.82f, 0.72f, 1f);
            AddOutline(hintObj);

            _mapPanel.SetActive(false);
        }

        private static LandmarkMarker CreateLandmarkLabel(Transform parent, string label, Vector3 worldPos, Color color)
        {
            GameObject obj = new GameObject("Landmark_" + label);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(140f, 24f);

            Text txt = obj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = $"◆ {label}";
            txt.fontSize = 14;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            AddOutline(obj);

            return new LandmarkMarker { worldPos = worldPos, rect = rect };
        }

        private void ResolvePlayer()
        {
            if (_playerTransform != null) return;
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj != null) _playerTransform = playerObj.transform;
        }

        private static float GetMapSize()
        {
            Terrain t = Terrain.activeTerrain;
            return t != null && t.terrainData != null ? t.terrainData.size.x : 520f;
        }

        private static Sprite CreateArrowSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color transparent = Color.clear;
            Color fill = new Color(1f, 0.90f, 0.30f, 1f);
            Color border = new Color(0.10f, 0.06f, 0.02f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1) - 0.5f) * 2f;
                    float absX = Mathf.Abs(nx);
                    float maxHalfWidth = ny >= 0.15f && ny <= 0.92f
                        ? Mathf.Lerp(0.65f, 0f, (ny - 0.15f) / 0.77f)
                        : -1f;
                    float bottomCutoff = 0.15f + (0.65f - absX) * 0.22f;

                    if (maxHalfWidth >= 0f && absX <= maxHalfWidth && ny >= bottomCutoff)
                    {
                        bool isBorder = absX > maxHalfWidth - 0.10f || ny < bottomCutoff + 0.06f;
                        tex.SetPixel(x, y, isBorder ? border : fill);
                    }
                    else
                    {
                        tex.SetPixel(x, y, transparent);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, TextAnchor alignment, Color color)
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
            outline.effectDistance = new Vector2(1.1f, -1.1f);
        }
    }
}
