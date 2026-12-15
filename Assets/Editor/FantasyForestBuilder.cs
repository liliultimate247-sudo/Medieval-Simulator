using System.Collections.Generic;
using MedievalSimulator.Monster;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Builds a large, dense fantasy forest on the right side of MainGame.unity
    /// using existing Polytope Studio assets and configures MonsterSpawner to spawn monsters inside it.
    /// </summary>
    public static class FantasyForestBuilder
    {
        private const string EnvRoot = "Assets/Enviroment/Polytope Studio/Lowpoly_Environments/Prefabs";
        private const string MonsterPrefabPath = "Assets/Monsters/Warrok/WarrokMonster.prefab";
        private const string MainGamePath = "Assets/Scenes/MainGame.unity";

        private const float WaterLevel = 5.65f;
        private const float ForestMinX = 295f;
        private const float ForestMaxX = 500f;
        private const float ForestMinZ = 30f;
        private const float ForestMaxZ = 355f;

        private static readonly Vector3 ForestSpawnCenter = new Vector3(385f, 0f, 190f);
        private const float ForestSpawnRadius = 65f;

        [MenuItem("Medieval Simulator/Add Dense Fantasy Forest (Right Side)")]
        public static void BuildRightSideFantasyForest()
        {
            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                Debug.LogError("[Medieval Simulator] No active Terrain found in MainGame.unity. Run 'Generate Fantasy Main Map' first.");
                return;
            }

            GameObject existingForest = GameObject.Find("EastFantasyForest");
            if (existingForest != null)
            {
                Object.DestroyImmediate(existingForest);
            }

            GameObject forestRoot = new GameObject("EastFantasyForest");
            Random.InitState(777);

            List<GameObject> trees = LoadPrefabs(EnvRoot + "/Trees");
            List<GameObject> shrubs = LoadPrefabs(EnvRoot + "/Shrubs");
            List<GameObject> plants = LoadPrefabs(EnvRoot + "/Plants");
            List<GameObject> mushrooms = LoadPrefabs(EnvRoot + "/Mushrooms");
            List<GameObject> rocks = LoadPrefabs(EnvRoot + "/Rocks");

            // Dense canopy trees
            ScatterInForest(trees, forestRoot.transform, "ForestTrees", terrain, 420, WaterLevel + 0.6f, 1.05f, 1.85f, useGroveNoise: false);
            // Undergrowth shrubs & plants
            ScatterInForest(shrubs, forestRoot.transform, "ForestShrubs", terrain, 260, WaterLevel + 0.3f, 0.9f, 1.45f, useGroveNoise: false);
            ScatterInForest(plants, forestRoot.transform, "ForestPlants", terrain, 280, WaterLevel + 0.25f, 0.9f, 1.4f, useGroveNoise: false);
            // Fantasy mushroom groves & standing stones
            ScatterInForest(mushrooms, forestRoot.transform, "ForestMushrooms", terrain, 180, WaterLevel + 0.4f, 0.95f, 1.55f, useGroveNoise: true);
            ScatterInForest(rocks, forestRoot.transform, "ForestRocks", terrain, 90, WaterLevel - 0.2f, 0.85f, 1.75f, useGroveNoise: true);

            ConfigureMonsterSpawnerForForest();

            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Medieval Simulator] Built dense EastFantasyForest on the right side of MainGame.unity and configured MonsterSpawner inside it.");
        }

        private static void ConfigureMonsterSpawnerForForest()
        {
            MonsterSpawner spawner = Object.FindFirstObjectByType<MonsterSpawner>();
            if (spawner == null)
            {
                GameObject spawnerObj = new GameObject("MonsterSpawner");
                spawner = spawnerObj.AddComponent<MonsterSpawner>();
            }

            SerializedObject so = new SerializedObject(spawner);

            if (so.FindProperty("monsterPrefab").objectReferenceValue == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPrefabPath);
                if (prefab != null)
                {
                    so.FindProperty("monsterPrefab").objectReferenceValue = prefab;
                }
            }

            if (so.FindProperty("playerTransform").objectReferenceValue == null)
            {
                GameObject playerObj = GameObject.Find("Player");
                if (playerObj != null)
                {
                    so.FindProperty("playerTransform").objectReferenceValue = playerObj.transform;
                }
            }

            so.FindProperty("spawnCount").intValue = 6;
            so.FindProperty("useSpawnZone").boolValue = true;
            so.FindProperty("zoneCenter").vector3Value = ForestSpawnCenter;
            so.FindProperty("zoneRadius").floatValue = ForestSpawnRadius;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ScatterInForest(
            List<GameObject> prefabs,
            Transform parent,
            string groupName,
            Terrain terrain,
            int count,
            float minHeight,
            float minScale,
            float maxScale,
            bool useGroveNoise)
        {
            if (prefabs.Count == 0) return;

            GameObject group = new GameObject(groupName);
            group.transform.SetParent(parent);

            Vector3 terrainPos = terrain.transform.position;
            int placed = 0;
            int attempts = 0;

            while (placed < count && attempts < count * 8)
            {
                attempts++;
                float x = Random.Range(ForestMinX, ForestMaxX);
                float z = Random.Range(ForestMinZ, ForestMaxZ);

                if (useGroveNoise)
                {
                    float noise = Mathf.PerlinNoise(x * 0.04f + 1.7f, z * 0.04f + 5.2f);
                    if (noise < 0.45f) continue;
                }

                float y = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrainPos.y;
                if (y < minHeight) continue;

                GameObject prefab = prefabs[Random.Range(0, prefabs.Count)];
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                instance.transform.position = new Vector3(x, y, z);
                instance.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                instance.transform.localScale = Vector3.one * Random.Range(minScale, maxScale);
                float sink = groupName.Contains("Tree") || groupName.Contains("Rock") ? 0.28f : 0.10f;
                TerrainGroundingTool.SnapObjectToTerrain(instance, terrain, sink);
                placed++;
            }
        }

        private static List<GameObject> LoadPrefabs(string folderPath)
        {
            List<GameObject> list = new List<GameObject>();
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) list.Add(prefab);
            }
            return list;
        }
    }
}
