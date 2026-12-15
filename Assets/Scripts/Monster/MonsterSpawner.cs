using UnityEngine;

namespace MedievalSimulator.Monster
{
    /// <summary>
    /// Spawns monsters on valid terrain far away from the player at game start.
    /// </summary>
    public class MonsterSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private GameObject monsterPrefab;
        [SerializeField] private GameObject[] monsterPrefabs;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private int spawnCount = 1;
        [SerializeField] private float minSpawnDistance = 65f;
        [SerializeField] private float maxSpawnDistance = 100f;

        [Header("Forest / Zone Spawn (Optional)")]
        [SerializeField] private bool useSpawnZone = true;
        [SerializeField] private Vector3 zoneCenter = new Vector3(345f, 0f, 185f);
        [SerializeField] private float zoneRadius = 60f;
        [SerializeField] private Vector3[] extraZoneCenters = new[] { new Vector3(353.6f, 0f, 343.2f) };
        [SerializeField] private float extraZoneRadius = 26f;

        [Header("Terrain & Structure Constraints")]
        [SerializeField] private float waterLevel = 11.5f;
        [SerializeField] private float terrainEdgeMargin = 15f;
        [SerializeField] private float minDistanceFromStructures = 18f;
        [SerializeField] private int maxPlacementAttempts = 50;

        private void Start()
        {
            bool hasArray = monsterPrefabs != null && monsterPrefabs.Length > 0;
            if (!hasArray && monsterPrefab == null)
            {
                Debug.LogWarning("[Medieval Simulator] MonsterSpawner has no monsterPrefab assigned.");
                return;
            }

            ResolvePlayerTransform();

            for (int i = 0; i < spawnCount; i++)
            {
                GameObject chosenPrefab = hasArray
                    ? (i < monsterPrefabs.Length ? monsterPrefabs[i] : monsterPrefabs[Random.Range(0, monsterPrefabs.Length)])
                    : monsterPrefab;

                if (chosenPrefab == null) continue;

                Vector3 spawnPos = FindFarSpawnPosition();
                Quaternion spawnRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                GameObject monster = Instantiate(chosenPrefab, spawnPos, spawnRot);
                monster.name = spawnCount == 1 ? chosenPrefab.name : $"{chosenPrefab.name}_{i + 1}";

                if (playerTransform != null && monster.TryGetComponent(out MonsterController controller))
                {
                    controller.SetTarget(playerTransform);
                }
            }
        }

        private void ResolvePlayerTransform()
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

        private Vector3 FindFarSpawnPosition()
        {
            Terrain terrain = Terrain.activeTerrain;
            Vector3 origin = playerTransform != null
                ? playerTransform.position
                : (terrain != null ? terrain.transform.position + terrain.terrainData.size * 0.5f : Vector3.zero);

            Vector3 bestPos = useSpawnZone ? zoneCenter : origin + new Vector3(minSpawnDistance, 0f, 0f);
            bool foundValid = false;

            for (int attempt = 0; attempt < maxPlacementAttempts; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float x;
                float z;

                if (useSpawnZone)
                {
                    bool useExtra = extraZoneCenters != null && extraZoneCenters.Length > 0 && Random.value < 0.4f;
                    Vector3 center = useExtra
                        ? extraZoneCenters[Random.Range(0, extraZoneCenters.Length)]
                        : zoneCenter;
                    float radius = useExtra ? extraZoneRadius : zoneRadius;
                    float dist = Random.Range(0f, radius);
                    x = center.x + Mathf.Cos(angle) * dist;
                    z = center.z + Mathf.Sin(angle) * dist;
                }
                else
                {
                    float distance = Random.Range(minSpawnDistance, maxSpawnDistance);
                    x = origin.x + Mathf.Cos(angle) * distance;
                    z = origin.z + Mathf.Sin(angle) * distance;
                }

                if (terrain != null)
                {
                    Vector3 terrainPos = terrain.transform.position;
                    Vector3 terrainSize = terrain.terrainData.size;

                    float minX = terrainPos.x + terrainEdgeMargin;
                    float maxX = terrainPos.x + terrainSize.x - terrainEdgeMargin;
                    float minZ = terrainPos.z + terrainEdgeMargin;
                    float maxZ = terrainPos.z + terrainSize.z - terrainEdgeMargin;

                    if (x < minX || x > maxX || z < minZ || z > maxZ)
                    {
                        continue;
                    }

                    // Keep forest/dungeon spawns on the monster side of the map (east of x=240)
                    if (useSpawnZone && x < 240f)
                    {
                        continue;
                    }

                    float y = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrainPos.y;
                    Vector3 candidate = new Vector3(x, y + 0.1f, z);

                    if (IsNearStructure(candidate))
                    {
                        continue;
                    }

                    if (!foundValid)
                    {
                        bestPos = candidate;
                        foundValid = true;
                    }

                    if (y >= waterLevel + 0.5f)
                    {
                        if (useSpawnZone && playerTransform != null)
                        {
                            float distToPlayer = Vector2.Distance(new Vector2(x, z), new Vector2(playerTransform.position.x, playerTransform.position.z));
                            if (distToPlayer < minSpawnDistance * 0.5f)
                            {
                                continue;
                            }
                        }
                        return candidate;
                    }
                }
                else
                {
                    return new Vector3(x, origin.y, z);
                }
            }

            if (terrain != null)
            {
                Vector3 terrainPos = terrain.transform.position;
                Vector3 terrainSize = terrain.terrainData.size;
                bestPos.x = Mathf.Clamp(bestPos.x, terrainPos.x + terrainEdgeMargin, terrainPos.x + terrainSize.x - terrainEdgeMargin);
                bestPos.z = Mathf.Clamp(bestPos.z, terrainPos.z + terrainEdgeMargin, terrainPos.z + terrainSize.z - terrainEdgeMargin);
                bestPos.y = terrain.SampleHeight(bestPos) + terrainPos.y + 0.1f;
            }

            return bestPos;
        }

        private bool IsNearStructure(Vector3 pos)
        {
            if (minDistanceFromStructures <= 0f) return false;

            float sqrMin = minDistanceFromStructures * minDistanceFromStructures;

            string[] safeGroups = { "RiverBridges", "SmallTown", "RoyalCastleCity" };
            foreach (string groupName in safeGroups)
            {
                GameObject group = GameObject.Find(groupName);
                if (group == null) continue;

                for (int i = 0; i < group.transform.childCount; i++)
                {
                    Vector3 sPos = group.transform.GetChild(i).position;
                    float dx = pos.x - sPos.x;
                    float dz = pos.z - sPos.z;
                    if (dx * dx + dz * dz < sqrMin) return true;
                }
            }

            GameObject env = GameObject.Find("PolytopeFantasyEnvironment");
            if (env != null)
            {
                Transform village = env.transform.Find("MedievalVillage");
                if (village != null)
                {
                    for (int i = 0; i < village.childCount; i++)
                    {
                        Vector3 vPos = village.GetChild(i).position;
                        float dx = pos.x - vPos.x;
                        float dz = pos.z - vPos.z;
                        if (dx * dx + dz * dz < sqrMin) return true;
                    }
                }
            }

            return false;
        }
    }
}
