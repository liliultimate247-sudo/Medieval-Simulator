using UnityEngine;
using UnityEngine.UI;

namespace MedievalSimulator.Monster
{
    /// <summary>
    /// Displays a world-space fantasy health bar above a monster's head that always faces the camera.
    /// </summary>
    public class MonsterHealthBar : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private MonsterController monster;

        [Header("Layout")]
        [SerializeField] private Vector3 headOffset = new Vector3(0f, 2.45f, 0f);
        [SerializeField] private Vector2 barSize = new Vector2(150f, 20f);
        [SerializeField] private float worldScale = 0.01f;
        [SerializeField] private float visibleDistance = 40f;

        [Header("Animation")]
        [SerializeField] private float fillLerpSpeed = 12f;
        [SerializeField] private float trailLerpSpeed = 4f;

        private Canvas _canvas;
        private Image _fillImage;
        private Image _trailImage;
        private Camera _mainCamera;
        private float _displayedRatio = 1f;
        private float _trailRatio = 1f;

        private void Awake()
        {
            if (monster == null)
            {
                monster = GetComponentInParent<MonsterController>();
            }
            _mainCamera = Camera.main;
            BuildWorldSpaceBar();
        }

        private void LateUpdate()
        {
            if (monster == null || _canvas == null) return;

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (monster.IsDead)
            {
                _canvas.enabled = false;
                return;
            }

            if (_mainCamera != null)
            {
                float dist = Vector3.Distance(_mainCamera.transform.position, transform.position);
                _canvas.enabled = dist <= visibleDistance;
                _canvas.transform.rotation = _mainCamera.transform.rotation;
            }

            float targetRatio = monster.MaxHealth > 0f
                ? Mathf.Clamp01(monster.CurrentHealth / monster.MaxHealth)
                : 0f;

            _displayedRatio = Mathf.Lerp(_displayedRatio, targetRatio, fillLerpSpeed * Time.deltaTime);
            if (targetRatio < _trailRatio)
            {
                _trailRatio = Mathf.Lerp(_trailRatio, targetRatio, trailLerpSpeed * Time.deltaTime);
            }
            else
            {
                _trailRatio = _displayedRatio;
            }

            if (_fillImage != null) _fillImage.fillAmount = _displayedRatio;
            if (_trailImage != null) _trailImage.fillAmount = _trailRatio;
        }

        private void BuildWorldSpaceBar()
        {
            GameObject canvasObj = new GameObject("MonsterHealthCanvas");
            canvasObj.transform.SetParent(transform, false);
            canvasObj.transform.localPosition = headOffset;
            canvasObj.transform.localScale = Vector3.one * worldScale;

            _canvas = canvasObj.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 5;

            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = barSize;

            // Outer gold/dark border frame
            GameObject frameObj = CreateUiChild("Frame", canvasObj.transform, 0f);
            Image frameImg = frameObj.AddComponent<Image>();
            frameImg.color = new Color(0.76f, 0.58f, 0.22f, 0.95f);

            // Dark inner slot
            GameObject bgObj = CreateUiChild("Background", canvasObj.transform, 2f);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.05f, 0.05f, 0.95f);

            Sprite whiteSprite = CreateSolidWhiteSprite();

            // Delayed amber damage trail
            GameObject trailObj = CreateUiChild("TrailFill", canvasObj.transform, 3f);
            _trailImage = trailObj.AddComponent<Image>();
            _trailImage.sprite = whiteSprite;
            _trailImage.type = Image.Type.Filled;
            _trailImage.fillMethod = Image.FillMethod.Horizontal;
            _trailImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            _trailImage.color = new Color(0.95f, 0.65f, 0.18f, 0.92f);

            // Main crimson health fill
            GameObject fillObj = CreateUiChild("HealthFill", canvasObj.transform, 3f);
            _fillImage = fillObj.AddComponent<Image>();
            _fillImage.sprite = whiteSprite;
            _fillImage.type = Image.Type.Filled;
            _fillImage.fillMethod = Image.FillMethod.Horizontal;
            _fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            _fillImage.color = new Color(0.84f, 0.14f, 0.16f, 1f);
        }

        private static GameObject CreateUiChild(string name, Transform parent, float padding)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            return obj;
        }

        private static Sprite CreateSolidWhiteSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] colors = new Color[16];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
        }
    }
}
