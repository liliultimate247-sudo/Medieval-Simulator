using MedievalSimulator.UI;
using UnityEngine;

namespace MedievalSimulator.Items
{
    /// <summary>
    /// Handles a dropped 3D gold coin: pops upward with a bounce animation,
    /// spins on the ground, and flies to the player when nearby.
    /// </summary>
    public class GoldCoinPickup : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _spawnTime;
        private bool _settled;
        private Transform _playerTransform;
        private float _bobPhase;

        private const float Gravity = -16f;
        private const float PickupDelay = 0.35f;
        private const float MagnetRadius = 3.5f;
        private const float PickupRadius = 0.9f;

        private static Material _sharedCoinMaterial;

        public static void SpawnCoins(Vector3 origin, int count)
        {
            EnsureCoinMaterial();

            for (int i = 0; i < count; i++)
            {
                GameObject coinObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                coinObj.name = "GoldCoin";
                coinObj.transform.position = origin;
                coinObj.transform.localScale = new Vector3(0.38f, 0.05f, 0.38f);
                coinObj.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);

                Collider col = coinObj.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                Renderer rend = coinObj.GetComponent<Renderer>();
                if (rend != null && _sharedCoinMaterial != null)
                {
                    rend.sharedMaterial = _sharedCoinMaterial;
                }

                GoldCoinPickup pickup = coinObj.AddComponent<GoldCoinPickup>();
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.4f, 0.4f);
                float horizSpeed = Random.Range(2.0f, 3.6f);
                float upSpeed = Random.Range(4.8f, 6.6f);
                pickup.Launch(new Vector3(Mathf.Cos(angle) * horizSpeed, upSpeed, Mathf.Sin(angle) * horizSpeed));
            }
        }

        public void Launch(Vector3 initialVelocity)
        {
            _velocity = initialVelocity;
            _spawnTime = Time.time;
            _bobPhase = Random.Range(0f, Mathf.PI * 2f);
            ResolvePlayer();
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, 200f * Time.deltaTime, Space.World);

            float groundY = SampleGroundY(transform.position) + 0.25f;

            if (!_settled)
            {
                _velocity.y += Gravity * Time.deltaTime;
                Vector3 nextPos = transform.position + _velocity * Time.deltaTime;

                if (nextPos.y <= groundY)
                {
                    nextPos.y = groundY;
                    if (Mathf.Abs(_velocity.y) > 2.2f)
                    {
                        _velocity.y = -_velocity.y * 0.38f;
                        _velocity.x *= 0.55f;
                        _velocity.z *= 0.55f;
                    }
                    else
                    {
                        _velocity = Vector3.zero;
                        _settled = true;
                    }
                }

                transform.position = nextPos;
            }
            else
            {
                Vector3 pos = transform.position;
                pos.y = groundY + Mathf.Sin(Time.time * 3.2f + _bobPhase) * 0.08f;
                transform.position = pos;
            }

            if (Time.time - _spawnTime < PickupDelay) return;

            if (_playerTransform == null)
            {
                ResolvePlayer();
                if (_playerTransform == null) return;
            }

            Vector3 targetPos = _playerTransform.position + Vector3.up * 1.0f;
            float dist = Vector3.Distance(transform.position, targetPos);

            if (dist <= PickupRadius)
            {
                PlayerHudUI.AddGold(1);
                Destroy(gameObject);
                return;
            }

            if (dist <= MagnetRadius)
            {
                _settled = true;
                transform.position = Vector3.MoveTowards(transform.position, targetPos, 11f * Time.deltaTime);
            }
        }

        private void ResolvePlayer()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                _playerTransform = playerObj.transform;
            }
        }

        private static float SampleGroundY(Vector3 pos)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                return terrain.SampleHeight(pos) + terrain.transform.position.y;
            }
            return 0f;
        }

        private static void EnsureCoinMaterial()
        {
            if (_sharedCoinMaterial != null) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return;

            _sharedCoinMaterial = new Material(shader);
            _sharedCoinMaterial.color = new Color(1.0f, 0.80f, 0.14f, 1f);
            if (_sharedCoinMaterial.HasProperty("_Metallic"))
            {
                _sharedCoinMaterial.SetFloat("_Metallic", 0.85f);
            }
            if (_sharedCoinMaterial.HasProperty("_Smoothness"))
            {
                _sharedCoinMaterial.SetFloat("_Smoothness", 0.78f);
            }
            if (_sharedCoinMaterial.HasProperty("_EmissionColor"))
            {
                _sharedCoinMaterial.EnableKeyword("_EMISSION");
                _sharedCoinMaterial.SetColor("_EmissionColor", new Color(0.45f, 0.30f, 0.02f, 1f));
            }
        }
    }
}
