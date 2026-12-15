using UnityEngine;
using UnityEngine.UI;

namespace MedievalSimulator.UI
{
    /// <summary>
    /// Creates and updates a top-right circular fantasy minimap showing the surrounding area
    /// and a directional marker for the player's position and facing.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform playerTransform;

        [Header("Minimap Settings")]
        [SerializeField] private float cameraHeight = 85f;
        [SerializeField] private float viewRadius = 22f;
        [SerializeField] private int renderTextureSize = 384;
        [SerializeField] private float minimapSize = 250f;
        [SerializeField] private Vector2 screenOffset = new Vector2(-24f, -24f);

        private Camera _minimapCamera;
        private RenderTexture _renderTexture;
        private RectTransform _playerMarkerRect;
        private bool _initialized;

        private void Start()
        {
            InitializeIfNeeded();
        }

        private void LateUpdate()
        {
            if (!_initialized) return;

            if (playerTransform == null)
            {
                ResolvePlayer();
                if (playerTransform == null) return;
            }

            Vector3 pos = playerTransform.position;
            _minimapCamera.transform.position = new Vector3(pos.x, pos.y + cameraHeight, pos.z);
            _minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            if (_playerMarkerRect != null)
            {
                _playerMarkerRect.localRotation = Quaternion.Euler(0f, 0f, -playerTransform.eulerAngles.y);
            }
        }

        private void OnDestroy()
        {
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
            }

            if (_minimapCamera != null)
            {
                Destroy(_minimapCamera.gameObject);
            }
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            ResolvePlayer();
            CreateMinimapCamera();
            CreateMinimapUi();
        }

        private void ResolvePlayer()
        {
            if (playerTransform != null) return;

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null)
            {
                playerObj = GameObject.Find("Player");
            }

            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        private void CreateMinimapCamera()
        {
            _renderTexture = new RenderTexture(renderTextureSize, renderTextureSize, 16, RenderTextureFormat.ARGB32)
            {
                name = "MinimapRenderTexture"
            };
            _renderTexture.Create();

            GameObject camObj = new GameObject("MinimapCamera");
            _minimapCamera = camObj.AddComponent<Camera>();
            _minimapCamera.orthographic = true;
            _minimapCamera.orthographicSize = viewRadius;
            _minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            _minimapCamera.backgroundColor = new Color(0.14f, 0.22f, 0.14f, 1f);
            _minimapCamera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
            _minimapCamera.nearClipPlane = 0.5f;
            _minimapCamera.farClipPlane = 250f;
            _minimapCamera.depth = -10;
            _minimapCamera.targetTexture = _renderTexture;

            // Disable shadows/flare overhead on minimap camera for clean readability
            _minimapCamera.allowMSAA = false;

            if (playerTransform != null)
            {
                Vector3 pos = playerTransform.position;
                camObj.transform.position = new Vector3(pos.x, pos.y + cameraHeight, pos.z);
            }
            camObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private void CreateMinimapUi()
        {
            Sprite circleSprite = CreateCircleSprite(128, filled: true);
            Sprite ringSprite = CreateCircleSprite(128, filled: false);
            Sprite arrowSprite = CreateArrowSprite(64);

            // Top-right container
            GameObject container = new GameObject("MinimapContainer");
            container.transform.SetParent(transform, false);
            RectTransform containerRect = container.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(1f, 1f);
            containerRect.anchorMax = new Vector2(1f, 1f);
            containerRect.pivot = new Vector2(1f, 1f);
            containerRect.anchoredPosition = screenOffset;
            containerRect.sizeDelta = new Vector2(minimapSize, minimapSize);

            // Circular mask
            GameObject maskObj = new GameObject("MinimapMask");
            maskObj.transform.SetParent(container.transform, false);
            RectTransform maskRect = maskObj.AddComponent<RectTransform>();
            StretchFull(maskRect, 6f);
            Image maskImg = maskObj.AddComponent<Image>();
            maskImg.sprite = circleSprite;
            Mask mask = maskObj.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            // Live map RawImage
            GameObject mapViewObj = new GameObject("MinimapView");
            mapViewObj.transform.SetParent(maskObj.transform, false);
            RectTransform mapViewRect = mapViewObj.AddComponent<RectTransform>();
            StretchFull(mapViewRect, 0f);
            RawImage rawImage = mapViewObj.AddComponent<RawImage>();
            rawImage.texture = _renderTexture;

            // Ornate gold ring frame
            GameObject frameObj = new GameObject("MinimapFrame");
            frameObj.transform.SetParent(container.transform, false);
            RectTransform frameRect = frameObj.AddComponent<RectTransform>();
            StretchFull(frameRect, 0f);
            Image frameImg = frameObj.AddComponent<Image>();
            frameImg.sprite = ringSprite;
            frameImg.raycastTarget = false;

            // Player directional arrow at center
            GameObject markerObj = new GameObject("PlayerMarker");
            markerObj.transform.SetParent(container.transform, false);
            _playerMarkerRect = markerObj.AddComponent<RectTransform>();
            _playerMarkerRect.anchorMin = new Vector2(0.5f, 0.5f);
            _playerMarkerRect.anchorMax = new Vector2(0.5f, 0.5f);
            _playerMarkerRect.pivot = new Vector2(0.5f, 0.5f);
            _playerMarkerRect.anchoredPosition = Vector2.zero;
            _playerMarkerRect.sizeDelta = new Vector2(28f, 28f);
            Image markerImg = markerObj.AddComponent<Image>();
            markerImg.sprite = arrowSprite;
            markerImg.raycastTarget = false;

            // North indicator ("N") at top of frame
            GameObject northObj = new GameObject("NorthLabel");
            northObj.transform.SetParent(container.transform, false);
            RectTransform northRect = northObj.AddComponent<RectTransform>();
            northRect.anchorMin = new Vector2(0.5f, 1f);
            northRect.anchorMax = new Vector2(0.5f, 1f);
            northRect.pivot = new Vector2(0.5f, 0.5f);
            northRect.anchoredPosition = new Vector2(0f, -6f);
            northRect.sizeDelta = new Vector2(24f, 18f);
            Text northText = northObj.AddComponent<Text>();
            northText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            northText.text = "N";
            northText.fontSize = 16;
            northText.fontStyle = FontStyle.Bold;
            northText.alignment = TextAnchor.MiddleCenter;
            northText.color = new Color(0.98f, 0.85f, 0.45f, 1f);
            Outline outline = northObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.05f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static void StretchFull(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static Sprite CreateCircleSprite(int size, bool filled)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            float outerRadius = half - 1f;
            float innerRadius = outerRadius - 7f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    if (filled)
                    {
                        float alpha = Mathf.Clamp01(outerRadius - dist);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        float outerAlpha = Mathf.Clamp01(outerRadius - dist);
                        float innerAlpha = Mathf.Clamp01(dist - innerRadius);
                        float alpha = Mathf.Clamp01(outerAlpha * innerAlpha);

                        bool isDarkEdge = dist > outerRadius - 1.5f || dist < innerRadius + 1.5f;
                        Color gold = (y > half)
                            ? new Color(0.95f, 0.80f, 0.42f, alpha)
                            : new Color(0.68f, 0.50f, 0.20f, alpha);
                        Color darkEdge = new Color(0.18f, 0.12f, 0.05f, alpha);
                        tex.SetPixel(x, y, isDarkEdge ? darkEdge : gold);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateArrowSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color transparent = new Color(0f, 0f, 0f, 0f);
            Color fill = new Color(1f, 0.88f, 0.35f, 1f);
            Color border = new Color(0.12f, 0.07f, 0.03f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1); // 0 bottom -> 1 top
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1) - 0.5f) * 2f; // -1..1
                    float absX = Mathf.Abs(nx);

                    // Arrowhead pointing up: width narrows from bottom (ny=0.15) to tip (ny=0.92)
                    float maxHalfWidth = ny >= 0.15f && ny <= 0.92f
                        ? Mathf.Lerp(0.65f, 0f, (ny - 0.15f) / 0.77f)
                        : -1f;

                    // Cut a slight V-notch at the bottom for a crisp pointer shape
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
    }
}
