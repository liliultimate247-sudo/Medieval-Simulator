using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Generates the 520x65x520 Open World Dark Fantasy map in Assets/Scenes/MainGame.unity:
    /// Central Capital + Grand Castle + Massive Outer Wall, 3 Outskirts Villages,
    /// Green Highlands, Ancient Forest, River System with Lakes & Bridges, and Forgotten Dungeon.
    /// </summary>
    public static class FantasyMapGenerator
    {
        private const string EnvBase = "Assets/Enviroment";
        private const string PolytopeRoot = EnvBase + "/Polytope Studio";
        private const string EnvRoot = PolytopeRoot + "/Lowpoly_Environments/Prefabs";
        private const string HelpersRoot = PolytopeRoot + "/Lowpoly_Demos/Environment_Free/Helpers";
        private const string VillageRoot = PolytopeRoot + "/Lowpoly_Village/Prefabs";
        private const string CastleRoot = EnvBase + "/Advance Studios/Medieval Castle/Prefabs";
        private const string DungeonRoot = EnvBase + "/DungeonModularPack/Prefabs";
        private const string ForgeRoot = EnvBase + "/Forge/Prefabs";
        private const string HouseLiteRoot = EnvBase + "/Medieval_house_lite/Prefabs";
        private const string PropsPackRoot = EnvBase + "/Medieval Props Pack 01/Universal Render Pipeline(URP)/Prefabs";
        private const string WaterMaterialPath = PolytopeRoot + "/Lowpoly_Environments/Sources/Materials/PT_Water_mat.mat";
        private const string BridgePrefabPath = PolytopeRoot + "/Lowpoly_Village/Prefabs/Modular/Bridge/PT_Wooden_Bridge_02.prefab";

        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string MainGamePath = "Assets/Scenes/MainGame.unity";
        private const string PauseMenuPath = "Assets/Scenes/PauseMenu.unity";
        private const string DeathScreenPath = "Assets/Scenes/DeathScreen.unity";

        private const float MapSize = 520f;
        private const float TerrainHeight = 65f;
        private const float WaterLevel = 11.5f;
        private const float PlainNorm = 0.22f;       // ~14.3m base highlands
        private const float CapitalOuterNorm = 0.275f; // ~17.9m city plateau
        private const float CapitalInnerNorm = 0.325f; // ~21.1m castle keep plateau
        private const float DungeonNorm = 0.245f;     // ~15.9m dungeon valley floor

        // Planned Open World Coordinates (normalized 0..1 on 520x520)
        private static readonly Vector2 SpawnNormalized = new Vector2(0.22f, 0.12f);
        private static readonly Vector2 VillageSouthNorm = new Vector2(0.22f, 0.18f);
        private static readonly Vector2 VillageWestNorm = new Vector2(0.15f, 0.68f);
        private static readonly Vector2 VillageSouthEastNorm = new Vector2(0.62f, 0.16f);
        private static readonly Vector2 CentralCapitalNorm = new Vector2(0.46f, 0.54f);
        private static readonly Vector2 DungeonNormPos = new Vector2(0.84f, 0.84f);
        private static readonly Vector2 NorthLakeNorm = new Vector2(0.38f, 0.80f);
        private static readonly Vector2 ForestPondNorm = new Vector2(0.76f, 0.24f);
        private static readonly Vector2 ForestBossClearingNorm = new Vector2(0.78f, 0.36f);

        [MenuItem("Medieval Simulator/Generate Fantasy Main Map")]
        public static void GenerateFantasyMap()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            UpgradeStandardMaterialsToUrp(new[]
            {
                EnvBase + "/Advance Studios",
                EnvBase + "/DungeonModularPack",
                EnvBase + "/Forge",
                EnvBase + "/Medieval_house_lite"
            });

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            SetupDarkFantasyLighting();
            Terrain terrain = CreateOpenWorldTerrain();
            PlaceWater();
            PlaceBridges(terrain);
            PlaceCentralCapital(terrain);
            PlaceOutskirtsVillages(terrain);
            PlaceForgottenDungeon(terrain);
            PlaceAncientForest(terrain);
            PlaceRiverAndLakeDecor(terrain);
            PlaceEnvironmentDetails(terrain);

            if (Camera.main != null)
            {
                float sx = MapSize * SpawnNormalized.x;
                float sz = MapSize * SpawnNormalized.y;
                float sy = terrain.SampleHeight(new Vector3(sx, 0f, sz));
                Camera.main.transform.position = new Vector3(sx, sy + 14f, sz - 22f);
                Camera.main.transform.rotation = Quaternion.Euler(20f, 15f, 0f);
            }

            EditorSceneManager.SaveScene(scene, MainGamePath);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            PlayerSetupTool.SetupPlayer();
            MonsterSetupTool.SetupMonster();
            TerrainGroundingTool.FixBridgeObstaclesAndCollidersMenu();

            Debug.Log("[Medieval Simulator] Generated 520x65x520 Open World Dark Fantasy map (Phases 1-10).");
        }

        [MenuItem("Medieval Simulator/Rebuild Royal Castle City")]
        public static void RebuildRoyalCastleOnly()
        {
            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return;

            GameObject existing = GameObject.Find("RoyalCastleCity");
            if (existing != null) Object.DestroyImmediate(existing);

            PlaceCentralCapital(terrain);
            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Medieval Simulator/Adjust Bridges in MainGame")]
        public static void AdjustBridgesInMainGame()
        {
            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return;

            GameObject existing = GameObject.Find("RiverBridges");
            if (existing != null) Object.DestroyImmediate(existing);

            PlaceBridges(terrain);
            TerrainGroundingTool.ApplyBridgeClearanceAndColliders();
            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
        }

        private static void SetupDarkFantasyLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.15f, 0.16f, 0.22f, 1f);
            RenderSettings.fogDensity = 0.0036f;
            RenderSettings.ambientLight = new Color(0.26f, 0.28f, 0.37f, 1f);

            Light[] lights = Object.FindObjectsByType<Light>();
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(0.78f, 0.82f, 0.95f, 1f);
                    l.intensity = 1.2f;
                    l.transform.rotation = Quaternion.Euler(28f, -42f, 0f);
                }
            }
        }

        private static Terrain CreateOpenWorldTerrain()
        {
            TerrainData data = new TerrainData
            {
                heightmapResolution = 513,
                alphamapResolution = 512,
                size = new Vector3(MapSize, TerrainHeight, MapSize)
            };

            int res = data.heightmapResolution;
            float[,] heights = new float[res, res];

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float nx = (float)x / (res - 1);
                    float ny = (float)y / (res - 1);

                    // Phase 1: Green Highlands rolling hills
                    float baseNoise = Mathf.PerlinNoise(nx * 3.2f + 1.7f, ny * 3.2f + 4.1f) * 0.16f;
                    float midNoise = Mathf.PerlinNoise(nx * 7.5f + 5.2f, ny * 7.5f + 2.8f) * 0.05f;
                    float h = PlainNorm + baseNoise + midNoise;

                    // Dramatic North & North-East Mountain Ranges (40-60m)
                    float neMountainMask = Mathf.Clamp01((nx - 0.58f) * 2.2f) * Mathf.Clamp01((ny - 0.58f) * 2.2f);
                    float northRim = Mathf.Clamp01((ny - 0.84f) * 5.0f);
                    float mountainNoise = Mathf.PerlinNoise(nx * 6f + 2.3f, ny * 6f + 8.1f);
                    h += (neMountainMask * 0.42f + northRim * 0.28f) * (0.55f + 0.45f * mountainNoise);

                    // Central Capital 2-tier plateau (city ring + higher castle keep)
                    float distCapital = Vector2.Distance(new Vector2(nx, ny), CentralCapitalNorm);
                    if (distCapital < 0.165f)
                    {
                        float tOuter = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distCapital - 0.125f) / 0.040f));
                        h = Mathf.Lerp(CapitalOuterNorm, h, tOuter);
                        if (distCapital < 0.065f)
                        {
                            float tInner = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distCapital - 0.042f) / 0.023f));
                            h = Mathf.Lerp(CapitalInnerNorm, CapitalOuterNorm, tInner);
                        }
                    }

                    // Outskirts Villages flat pads
                    h = FlattenPad(h, nx, ny, SpawnNormalized, 0.055f, PlainNorm);
                    h = FlattenPad(h, nx, ny, VillageSouthNorm, 0.065f, PlainNorm);
                    h = FlattenPad(h, nx, ny, VillageWestNorm, 0.065f, PlainNorm + 0.02f);
                    h = FlattenPad(h, nx, ny, VillageSouthEastNorm, 0.065f, PlainNorm);

                    // Forgotten Dungeon valley nestled in NE Mountains
                    h = FlattenPad(h, nx, ny, DungeonNormPos, 0.075f, DungeonNorm);

                    // Forest Boss Clearing
                    h = FlattenPad(h, nx, ny, ForestBossClearingNorm, 0.045f, PlainNorm + 0.01f);

                    // Phase 2: River System & Lakes (gentle banks, riverbed below WaterLevel = 11.5m -> 0.177f)
                    float riverDist = GetRiverDistance(nx, ny);
                    if (riverDist < 0.052f)
                    {
                        float bankT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((riverDist - 0.015f) / 0.037f));
                        h = Mathf.Lerp(PlainNorm, h, bankT);

                        if (riverDist < 0.017f)
                        {
                            float bedT = Mathf.SmoothStep(0f, 1f, riverDist / 0.017f);
                            h = Mathf.Lerp(0.130f, PlainNorm, bedT); // 0.130 * 65 = 8.45m (< 11.5m)
                        }
                    }

                    h = CarveLake(h, nx, ny, NorthLakeNorm, 0.080f, 0.125f);
                    h = CarveLake(h, nx, ny, ForestPondNorm, 0.048f, 0.130f);

                    heights[y, x] = Mathf.Clamp01(h);
                }
            }

            data.SetHeights(0, 0, heights);

            TerrainLayer grassLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(HelpersRoot + "/Ground_Layer_01.terrainlayer");
            TerrainLayer dirtLayer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(HelpersRoot + "/Ground_Layer_02.terrainlayer");
            TerrainLayer rockLayer = GetOrCreateMountainRockLayer();

            if (grassLayer != null && dirtLayer != null && rockLayer != null)
            {
                data.terrainLayers = new[] { grassLayer, dirtLayer, rockLayer };
                PaintTerrainSplatmap(data);
            }
            else if (grassLayer != null && dirtLayer != null)
            {
                data.terrainLayers = new[] { grassLayer, dirtLayer };
                PaintTerrainSplatmap(data);
            }
            else if (grassLayer != null)
            {
                data.terrainLayers = new[] { grassLayer };
            }
            else
            {
                data.terrainLayers = new[] { GetOrCreateFallbackGrassLayer() };
            }

            AssetDatabase.CreateAsset(data, "Assets/Scenes/MainGameTerrain.asset");
            GameObject terrainObj = Terrain.CreateTerrainGameObject(data);
            terrainObj.name = "FantasyTerrain";
            return terrainObj.GetComponent<Terrain>();
        }

        private static float FlattenPad(float currentH, float nx, float ny, Vector2 center, float radius, float targetH)
        {
            float dist = Vector2.Distance(new Vector2(nx, ny), center);
            if (dist >= radius) return currentH;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dist - radius * 0.65f) / (radius * 0.35f)));
            return Mathf.Lerp(targetH, currentH, t);
        }

        private static float CarveLake(float currentH, float nx, float ny, Vector2 center, float radius, float bedH)
        {
            float dist = Vector2.Distance(new Vector2(nx, ny), center);
            if (dist >= radius) return currentH;
            float t = Mathf.SmoothStep(0f, 1f, dist / radius);
            return Mathf.Lerp(bedH, Mathf.Min(currentH, PlainNorm + 0.01f), t);
        }

        private static void PaintTerrainSplatmap(TerrainData data)
        {
            int alphaRes = data.alphamapResolution;
            int layerCount = data.terrainLayers.Length;
            float[,,] splatmap = new float[alphaRes, alphaRes, layerCount];

            for (int y = 0; y < alphaRes; y++)
            {
                for (int x = 0; x < alphaRes; x++)
                {
                    float nx = (float)x / (alphaRes - 1);
                    float ny = (float)y / (alphaRes - 1);

                    float steepness = data.GetSteepness(ny, nx);
                    float height = data.GetInterpolatedHeight(ny, nx);

                    float rockWeight = layerCount >= 3
                        ? Mathf.Clamp01(Mathf.Max((steepness - 25f) / 14f, (height - 26f) / 12f))
                        : 0f;

                    float slopeWeight = Mathf.Clamp01((steepness - 18f) / 14f);
                    float shoreWeight = height < WaterLevel + 0.9f ? Mathf.Clamp01((WaterLevel + 0.9f - height) / 1.1f) : 0f;
                    float pathDist = GetDirtPathDistance(ny, nx);
                    float pathWeight = pathDist < 0.012f ? Mathf.SmoothStep(1f, 0f, pathDist / 0.012f) * 0.95f : 0f;
                    float capitalWeight = Vector2.Distance(new Vector2(ny, nx), CentralCapitalNorm) < 0.13f ? 0.55f : 0f;
                    float dungeonWeight = Vector2.Distance(new Vector2(ny, nx), DungeonNormPos) < 0.06f ? 0.9f : 0f;

                    float dirtWeight = Mathf.Clamp01(Mathf.Max(slopeWeight, Mathf.Max(shoreWeight * 0.85f, Mathf.Max(pathWeight, Mathf.Max(capitalWeight, dungeonWeight)))));
                    dirtWeight = Mathf.Min(dirtWeight, 1f - rockWeight);
                    float grassWeight = Mathf.Clamp01(1f - rockWeight - dirtWeight);

                    splatmap[x, y, 0] = grassWeight;
                    splatmap[x, y, 1] = dirtWeight;
                    if (layerCount >= 3) splatmap[x, y, 2] = rockWeight;
                }
            }

            data.SetAlphamaps(0, 0, splatmap);
        }

        private static float GetDirtPathDistance(float nx, float ny)
        {
            Vector2 p = new Vector2(nx, ny);
            float minDist = float.MaxValue;

            // Main Road: Spawn -> VillageSouth -> Central Capital South Gate
            minDist = Mathf.Min(minDist, PathSegmentDist(p, new[] { SpawnNormalized, VillageSouthNorm, new Vector2(0.34f, 0.34f), new Vector2(0.46f, 0.40f), CentralCapitalNorm }));
            // West Road: Central Capital -> VillageWest
            minDist = Mathf.Min(minDist, PathSegmentDist(p, new[] { CentralCapitalNorm, new Vector2(0.30f, 0.60f), VillageWestNorm }));
            // East Road: Central Capital -> Main East Bridge -> Forest Boss Clearing -> Forgotten Dungeon
            minDist = Mathf.Min(minDist, PathSegmentDist(p, new[] { CentralCapitalNorm, new Vector2(0.62f, GetRiverCenterY(0.62f)), ForestBossClearingNorm, new Vector2(0.80f, 0.60f), DungeonNormPos }));
            // South Road: VillageSouth -> South Bridge -> VillageSouthEast
            minDist = Mathf.Min(minDist, PathSegmentDist(p, new[] { VillageSouthNorm, new Vector2(0.44f, 0.17f), VillageSouthEastNorm }));

            return minDist;
        }

        private static float PathSegmentDist(Vector2 p, Vector2[] pts)
        {
            float min = float.MaxValue;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[i + 1];
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq < 0.000001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                min = Mathf.Min(min, Vector2.Distance(p, a + ab * t));
            }
            return min;
        }

        private static float GetRiverCenterY(float nx)
        {
            return 0.96f - nx * 0.88f + Mathf.Sin(nx * Mathf.PI * 2.4f) * 0.035f;
        }

        private static float GetRiverDistance(float nx, float ny)
        {
            if (nx < 0.12f || nx > 0.94f) return 1f;
            return Mathf.Abs(ny - GetRiverCenterY(nx));
        }

        private static void PlaceWater()
        {
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "FantasyWaterSurface";
            water.transform.position = new Vector3(MapSize * 0.5f, WaterLevel, MapSize * 0.5f);
            water.transform.localScale = new Vector3(MapSize / 10f, 1f, MapSize / 10f);

            Collider col = water.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterialPath);
            if (waterMat != null) water.GetComponent<Renderer>().sharedMaterial = waterMat;
        }

        private static void PlaceBridges(Terrain terrain)
        {
            GameObject bridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BridgePrefabPath);
            if (bridgePrefab == null) return;

            GameObject bridgeGroup = new GameObject("RiverBridges");
            float[] crossingNx = { 0.30f, 0.62f, 0.84f };

            for (int i = 0; i < crossingNx.Length; i++)
            {
                float nx = crossingNx[i];
                float ny = GetRiverCenterY(nx);

                float nextNy = GetRiverCenterY(nx + 0.01f);
                float prevNy = GetRiverCenterY(nx - 0.01f);
                Vector3 riverDir = new Vector3(0.02f, 0f, nextNy - prevNy).normalized;
                Vector3 acrossDir = Vector3.Cross(Vector3.up, riverDir).normalized;

                GameObject bridge = (GameObject)PrefabUtility.InstantiatePrefab(bridgePrefab, bridgeGroup.transform);
                bridge.name = $"WoodenBridge_{i + 1}";

                Renderer[] renderers = bridge.GetComponentsInChildren<Renderer>();
                bool lengthAlongX = true;
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);
                    lengthAlongX = b.size.x >= b.size.z;
                }

                Quaternion alignRot = Quaternion.LookRotation(acrossDir, Vector3.up);
                if (lengthAlongX) alignRot *= Quaternion.Euler(0f, 90f, 0f);

                Vector3 centerWorld = new Vector3(nx * MapSize, 0f, ny * MapSize);
                Vector3 bankA = centerWorld + acrossDir * 11f;
                Vector3 bankB = centerWorld - acrossDir * 11f;
                float hA = terrain.SampleHeight(bankA) + terrain.transform.position.y;
                float hB = terrain.SampleHeight(bankB) + terrain.transform.position.y;
                float bankY = Mathf.Min(hA, hB);

                bridge.transform.position = new Vector3(centerWorld.x, bankY - 0.58f, centerWorld.z);
                bridge.transform.rotation = alignRot;
                bridge.transform.localScale = lengthAlongX
                    ? new Vector3(2.9f, 1.15f, 1.7f)
                    : new Vector3(1.7f, 1.15f, 2.9f);

                foreach (MeshFilter mf in bridge.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>();
                }
            }
        }

        private static void PlaceCentralCapital(Terrain terrain)
        {
            GameObject cityGroup = new GameObject("RoyalCastleCity");
            Vector3 center = new Vector3(CentralCapitalNorm.x * MapSize, 0f, CentralCapitalNorm.y * MapSize);

            GameObject castlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CastleRoot + "/Castle.prefab");
            GameObject houseAPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CastleRoot + "/House A.prefab");
            GameObject houseBPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CastleRoot + "/House B.prefab");
            GameObject towerAPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CastleRoot + "/Tower A.prefab");
            GameObject towerBPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CastleRoot + "/Tower B.prefab");
            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CastleRoot + "/Wall.prefab");
            GameObject gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CastleRoot + "/Double Door Frame.prefab");

            // Grand Castle at the elevated center (grounded cleanly, no artificial +Y float)
            if (castlePrefab != null)
            {
                GameObject castle = (GameObject)PrefabUtility.InstantiatePrefab(castlePrefab, cityGroup.transform);
                castle.name = "KingsCastleKeep";
                castle.transform.position = center;
                castle.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                castle.transform.localScale = Vector3.one * 2.6f;
                TerrainGroundingTool.SnapObjectToTerrain(castle, terrain, 0.35f);
                AddBuildingCollider(castle);
            }

            GameObject spirePrefab = towerBPrefab != null ? towerBPrefab : towerAPrefab;
            if (spirePrefab != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    float angle = (i / 4f) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                    Vector3 spirePos = center + new Vector3(Mathf.Cos(angle) * 16f, 0f, Mathf.Sin(angle) * 16f);
                    GameObject spire = (GameObject)PrefabUtility.InstantiatePrefab(spirePrefab, cityGroup.transform);
                    spire.name = "RoyalSpire_" + i;
                    spire.transform.position = spirePos;
                    spire.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
                    spire.transform.localScale = Vector3.one * 2.3f;
                    TerrainGroundingTool.SnapObjectToTerrain(spire, terrain, 0.35f);
                    AddBuildingCollider(spire);
                }
            }

            // Dense City Districts (2 rings)
            PlaceCityHouseRing(cityGroup.transform, terrain, center, houseAPrefab, houseBPrefab, 32f, 12, 1.8f);
            PlaceCityHouseRing(cityGroup.transform, terrain, center, houseAPrefab, houseBPrefab, 52f, 20, 1.9f);

            // Massive Outer Wall (radius 72m, 28 segments, South Gate + East Gate)
            float wallRadius = 72f;
            int wallSegments = 28;
            for (int i = 0; i < wallSegments; i++)
            {
                float angle = (i / (float)wallSegments) * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * wallRadius, 0f, Mathf.Sin(angle) * wallRadius);
                Quaternion rot = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);

                if (i == 21 || i == 0)
                {
                    if (gatePrefab != null)
                    {
                        GameObject gate = (GameObject)PrefabUtility.InstantiatePrefab(gatePrefab, cityGroup.transform);
                        gate.name = i == 21 ? "CitySouthGate" : "CityEastGate";
                        gate.transform.position = pos;
                        gate.transform.rotation = rot;
                        gate.transform.localScale = Vector3.one * 2.25f;
                        TerrainGroundingTool.SnapObjectToTerrain(gate, terrain, 0.3f);
                    }
                    CreateAccentLight(cityGroup.transform, "GateLight_" + i, pos + Vector3.up * 6f, new Color(1f, 0.72f, 0.32f), 32f, 3.2f);
                    continue;
                }

                GameObject segPrefab = (i % 3 == 0 && towerAPrefab != null) ? towerAPrefab : wallPrefab;
                if (segPrefab == null) continue;

                GameObject seg = (GameObject)PrefabUtility.InstantiatePrefab(segPrefab, cityGroup.transform);
                seg.transform.position = pos;
                seg.transform.rotation = rot;
                seg.transform.localScale = Vector3.one * 2.0f;
                TerrainGroundingTool.SnapObjectToTerrain(seg, terrain, 0.35f);
                AddBuildingCollider(seg);
            }

            CreateAccentLight(cityGroup.transform, "CastleCrownLight", center + Vector3.up * 16f, new Color(1f, 0.78f, 0.42f), 50f, 3.2f);
        }

        private static void PlaceCityHouseRing(Transform parent, Terrain terrain, Vector3 center, GameObject houseA, GameObject houseB, float radius, int count, float scale)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + 0.1f;
                // Keep South & East gate avenues clear
                if (Mathf.Abs(Mathf.Sin(angle) + 1f) < 0.16f || Mathf.Abs(Mathf.Cos(angle) - 1f) < 0.12f) continue;

                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                GameObject hPrefab = (i % 2 == 0 && houseA != null) ? houseA : houseB;
                if (hPrefab == null) continue;

                GameObject house = (GameObject)PrefabUtility.InstantiatePrefab(hPrefab, parent);
                house.transform.position = pos;
                house.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
                house.transform.localScale = Vector3.one * scale;
                TerrainGroundingTool.SnapObjectToTerrain(house, terrain, 0.3f);
                AddBuildingCollider(house);
            }
        }

        private static void PlaceOutskirtsVillages(Terrain terrain)
        {
            GameObject villagesRoot = new GameObject("OutskirtsVillages");
            BuildSingleVillage(villagesRoot.transform, "Village_South", VillageSouthNorm, terrain, 5, includeForge: true);
            BuildSingleVillage(villagesRoot.transform, "Village_West", VillageWestNorm, terrain, 4, includeForge: false);
            BuildSingleVillage(villagesRoot.transform, "Village_SouthEast", VillageSouthEastNorm, terrain, 4, includeForge: false);
        }

        private static void BuildSingleVillage(Transform parent, string villageName, Vector2 normCenter, Terrain terrain, int houseCount, bool includeForge)
        {
            GameObject group = new GameObject(villageName);
            group.transform.SetParent(parent);
            Vector3 center = new Vector3(normCenter.x * MapSize, 0f, normCenter.y * MapSize);

            GameObject houseLite = AssetDatabase.LoadAssetAtPath<GameObject>(HouseLiteRoot + "/medieval_house_lite_v2.prefab");
            GameObject forgeBuilding = AssetDatabase.LoadAssetAtPath<GameObject>(ForgeRoot + "/Building.prefab");
            GameObject lamppost = AssetDatabase.LoadAssetAtPath<GameObject>(HouseLiteRoot + "/modular elements/lamppost.prefab");
            List<GameObject> polyVillage = LoadPrefabs(VillageRoot);
            List<GameObject> props = LoadPrefabs(PropsPackRoot);

            for (int i = 0; i < houseCount; i++)
            {
                float angle = (i / (float)houseCount) * Mathf.PI * 2f + 0.35f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * 19f, 0f, Mathf.Sin(angle) * 19f);
                GameObject prefab = (i == 0 && includeForge && forgeBuilding != null) ? forgeBuilding
                    : (i % 2 == 1 && houseLite != null) ? houseLite
                    : (polyVillage.Count > 0 ? polyVillage[i % polyVillage.Count] : houseLite);

                if (prefab == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);
                inst.transform.localScale = Vector3.one * 1.65f;
                TerrainGroundingTool.SnapObjectToTerrain(inst, terrain, 0.28f);
                AddBuildingCollider(inst);
            }

            if (lamppost != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float angle = (i / 3f) * Mathf.PI * 2f;
                    Vector3 pos = center + new Vector3(Mathf.Cos(angle) * 9f, 0f, Mathf.Sin(angle) * 9f);
                    GameObject lamp = (GameObject)PrefabUtility.InstantiatePrefab(lamppost, group.transform);
                    lamp.transform.position = pos;
                    lamp.transform.localScale = Vector3.one * 1.35f;
                    TerrainGroundingTool.SnapObjectToTerrain(lamp, terrain, 0.1f);
                    CreateAccentLight(group.transform, villageName + "_Light_" + i, pos + Vector3.up * 3.5f, new Color(1f, 0.68f, 0.30f), 18f, 2.2f);
                }
            }

            if (props.Count > 0)
            {
                for (int i = 0; i < 6; i++)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    Vector3 pos = center + new Vector3(Mathf.Cos(angle) * Random.Range(6f, 13f), 0f, Mathf.Sin(angle) * Random.Range(6f, 13f));
                    GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(props[Random.Range(0, props.Count)], group.transform);
                    prop.transform.position = pos;
                    prop.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    prop.transform.localScale = Vector3.one * 1.35f;
                    TerrainGroundingTool.SnapObjectToTerrain(prop, terrain, 0.1f);
                }
            }
        }

        private static void PlaceForgottenDungeon(Terrain terrain)
        {
            GameObject dungeonGroup = new GameObject("DarkDungeon");
            Vector3 center = new Vector3(DungeonNormPos.x * MapSize, 0f, DungeonNormPos.y * MapSize);

            GameObject archPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonRoot + "/Arch_A.prefab");
            GameObject pillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonRoot + "/Pillar_A.prefab");
            GameObject wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonRoot + "/Wall_A.prefab");
            GameObject tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonRoot + "/Tile_A.prefab");
            GameObject torchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonRoot + "/Torch_A.prefab");

            if (tilePrefab != null)
            {
                for (int gx = -2; gx <= 2; gx++)
                {
                    for (int gz = -2; gz <= 2; gz++)
                    {
                        Vector3 pos = center + new Vector3(gx * 7.2f, 0f, gz * 7.2f);
                        GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab, dungeonGroup.transform);
                        tile.transform.position = pos;
                        tile.transform.localScale = Vector3.one * 1.85f;
                        TerrainGroundingTool.SnapObjectToTerrain(tile, terrain, 0.12f);
                    }
                }
            }

            float arenaRadius = 25f;
            int pieces = 12;
            for (int i = 0; i < pieces; i++)
            {
                float angle = (i / (float)pieces) * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle) * arenaRadius, 0f, Mathf.Sin(angle) * arenaRadius);
                Quaternion rot = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);

                GameObject prefab = (i == 7 || i == 8) && archPrefab != null ? archPrefab
                    : (i % 2 == 0 && pillarPrefab != null) ? pillarPrefab
                    : wallPrefab;

                if (prefab == null) continue;

                GameObject piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, dungeonGroup.transform);
                piece.transform.position = pos;
                piece.transform.rotation = rot;
                piece.transform.localScale = Vector3.one * 2.0f;
                TerrainGroundingTool.SnapObjectToTerrain(piece, terrain, 0.28f);
                AddBuildingCollider(piece);

                if (i % 3 == 0 && torchPrefab != null)
                {
                    GameObject torch = (GameObject)PrefabUtility.InstantiatePrefab(torchPrefab, dungeonGroup.transform);
                    torch.transform.position = pos + (center - pos).normalized * 2.4f + Vector3.up * 2.2f;
                    torch.transform.localScale = Vector3.one * 1.45f;
                    CreateAccentLight(dungeonGroup.transform, "DungeonTorch_" + i, torch.transform.position + Vector3.up * 0.9f, new Color(0.95f, 0.28f, 0.18f), 22f, 2.8f);
                }
            }

            CreateAccentLight(dungeonGroup.transform, "DungeonCoreLight", center + Vector3.up * 6f, new Color(0.65f, 0.25f, 0.85f), 28f, 2.2f);

            // Entrance stone corridor leading into the Dungeon Boss Arena
            if (tilePrefab != null)
            {
                Vector3 swDir = new Vector3(-1f, 0f, -1f).normalized;
                for (int step = 1; step <= 4; step++)
                {
                    Vector3 cPos = center + swDir * (25f + step * 7f);
                    GameObject cTile = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab, dungeonGroup.transform);
                    cTile.transform.position = cPos;
                    cTile.transform.localScale = Vector3.one * 1.85f;
                    TerrainGroundingTool.SnapObjectToTerrain(cTile, terrain, 0.12f);
                }
            }
        }

        private static void PlaceAncientForest(Terrain terrain)
        {
            GameObject forestRoot = new GameObject("EastFantasyForest");
            Random.InitState(777);

            List<GameObject> trees = LoadPrefabs(EnvRoot + "/Trees");
            List<GameObject> shrubs = LoadPrefabs(EnvRoot + "/Shrubs");
            List<GameObject> plants = LoadPrefabs(EnvRoot + "/Plants");
            List<GameObject> mushrooms = LoadPrefabs(EnvRoot + "/Mushrooms");
            List<GameObject> rocks = LoadPrefabs(EnvRoot + "/Rocks");

            ScatterInBounds(trees, forestRoot.transform, "ForestTrees", terrain, 340, 335f, 490f, 75f, 300f, WaterLevel + 0.6f, 1.05f, 1.85f);
            ScatterInBounds(shrubs, forestRoot.transform, "ForestShrubs", terrain, 200, 335f, 490f, 75f, 300f, WaterLevel + 0.3f, 0.9f, 1.45f);
            ScatterInBounds(plants, forestRoot.transform, "ForestPlants", terrain, 220, 335f, 490f, 75f, 300f, WaterLevel + 0.25f, 0.9f, 1.4f);
            ScatterInBounds(mushrooms, forestRoot.transform, "ForestMushrooms", terrain, 140, 335f, 490f, 75f, 300f, WaterLevel + 0.4f, 0.95f, 1.55f);
            ScatterInBounds(rocks, forestRoot.transform, "ForestRocks", terrain, 75, 335f, 490f, 75f, 300f, WaterLevel - 0.2f, 0.85f, 1.75f);
        }

        private static void PlaceRiverAndLakeDecor(Terrain terrain)
        {
            List<GameObject> rocks = LoadPrefabs(EnvRoot + "/Rocks");
            List<GameObject> flowers = LoadPrefabs(EnvRoot + "/Flowers");
            List<GameObject> mushrooms = LoadPrefabs(EnvRoot + "/Mushrooms");
            List<GameObject> plants = LoadPrefabs(EnvRoot + "/Plants");

            GameObject decorGroup = new GameObject("FantasyWaterfrontDecor");
            Random.InitState(512);

            for (int i = 0; i < 110; i++)
            {
                float nx = Random.Range(0.14f, 0.90f);
                float side = Random.value > 0.5f ? 1f : -1f;
                float ny = GetRiverCenterY(nx) + side * Random.Range(0.017f, 0.030f);

                float wx = nx * MapSize;
                float wz = ny * MapSize;
                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz));
                if (wy < WaterLevel + 0.1f) continue;

                List<GameObject> pool = (i % 3 == 0 && rocks.Count > 0) ? rocks
                    : (i % 3 == 1 && mushrooms.Count > 0) ? mushrooms
                    : (flowers.Count > 0 ? flowers : plants);

                if (pool.Count == 0) continue;

                GameObject prefab = pool[Random.Range(0, pool.Count)];
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, decorGroup.transform);
                inst.transform.position = new Vector3(wx, wy, wz);
                inst.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                inst.transform.localScale = Vector3.one * Random.Range(0.85f, 1.45f);
                TerrainGroundingTool.SnapObjectToTerrain(inst, terrain, pool == rocks ? 0.25f : 0.08f);
            }
        }

        private static void PlaceEnvironmentDetails(Terrain terrain)
        {
            List<GameObject> trees = LoadPrefabs(EnvRoot + "/Trees");
            List<GameObject> rocks = LoadPrefabs(EnvRoot + "/Rocks");
            List<GameObject> shrubs = LoadPrefabs(EnvRoot + "/Shrubs");
            List<GameObject> plants = LoadPrefabs(EnvRoot + "/Plants");
            List<GameObject> flowers = LoadPrefabs(EnvRoot + "/Flowers");

            GameObject grass1 = AssetDatabase.LoadAssetAtPath<GameObject>(HelpersRoot + "/PT_Grass_02_v1.prefab");
            GameObject highGrass = AssetDatabase.LoadAssetAtPath<GameObject>(HelpersRoot + "/PT_High_Grass_02_v1.prefab");
            if (grass1 != null) plants.Add(grass1);
            if (highGrass != null) plants.Add(highGrass);

            GameObject envParent = new GameObject("PolytopeFantasyEnvironment");
            Random.InitState(108);

            ScatterInBounds(trees, envParent.transform, "Trees", terrain, 180, 18f, MapSize - 18f, 18f, MapSize - 18f, WaterLevel + 0.6f, 0.95f, 1.65f);
            ScatterInBounds(rocks, envParent.transform, "Rocks", terrain, 120, 16f, MapSize - 16f, 16f, MapSize - 16f, WaterLevel - 0.2f, 0.8f, 1.65f);
            ScatterInBounds(shrubs, envParent.transform, "Shrubs", terrain, 180, 16f, MapSize - 16f, 16f, MapSize - 16f, WaterLevel + 0.25f, 0.85f, 1.35f);
            ScatterInBounds(plants, envParent.transform, "Plants", terrain, 340, 16f, MapSize - 16f, 16f, MapSize - 16f, WaterLevel + 0.25f, 0.9f, 1.45f);
            ScatterInBounds(flowers, envParent.transform, "Flowers", terrain, 220, 16f, MapSize - 16f, 16f, MapSize - 16f, WaterLevel + 0.25f, 0.85f, 1.35f);
        }

        private static void ScatterInBounds(
            List<GameObject> prefabs,
            Transform parent,
            string groupName,
            Terrain terrain,
            int count,
            float minX,
            float maxX,
            float minZ,
            float maxZ,
            float minHeight,
            float minScale,
            float maxScale)
        {
            if (prefabs.Count == 0) return;

            GameObject group = new GameObject(groupName);
            group.transform.SetParent(parent);

            int placed = 0;
            int attempts = 0;

            while (placed < count && attempts < count * 8)
            {
                attempts++;
                float x = Random.Range(minX, maxX);
                float z = Random.Range(minZ, maxZ);
                Vector2 norm = new Vector2(x / MapSize, z / MapSize);

                if (Vector2.Distance(norm, SpawnNormalized) < 0.055f) continue;
                if (Vector2.Distance(norm, VillageSouthNorm) < 0.07f) continue;
                if (Vector2.Distance(norm, VillageWestNorm) < 0.07f) continue;
                if (Vector2.Distance(norm, VillageSouthEastNorm) < 0.07f) continue;
                if (Vector2.Distance(norm, CentralCapitalNorm) < 0.155f) continue;
                if (Vector2.Distance(norm, DungeonNormPos) < 0.065f) continue;
                if (Vector2.Distance(norm, ForestBossClearingNorm) < 0.035f) continue;
                if (GetDirtPathDistance(norm.x, norm.y) < 0.015f) continue;

                float y = terrain.SampleHeight(new Vector3(x, 0f, z));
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

        private static void AddBuildingCollider(GameObject root)
        {
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.GetComponent<Collider>() == null && mf.sharedMesh != null)
                {
                    mf.gameObject.AddComponent<MeshCollider>();
                }
            }
        }

        private static void CreateAccentLight(Transform parent, string name, Vector3 pos, Color color, float range, float intensity)
        {
            GameObject lightObj = new GameObject(name);
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.position = pos;
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
        }

        private static void UpgradeStandardMaterialsToUrp(string[] folders)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            int upgraded = 0;
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                string[] guids = AssetDatabase.FindAssets("t:Material", new[] { folder });
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null || mat.shader == null) continue;

                    if (!mat.enableInstancing)
                    {
                        mat.enableInstancing = true;
                        EditorUtility.SetDirty(mat);
                    }

                    if (mat.shader.name == "Standard" || mat.shader.name == "Hidden/InternalErrorShader")
                    {
                        Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                        Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                        Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;

                        mat.shader = urpLit;
                        if (mainTex != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                        if (bumpMap != null && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", bumpMap);
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                        EditorUtility.SetDirty(mat);
                        upgraded++;
                    }
                }
            }

            if (upgraded > 0) AssetDatabase.SaveAssets();
        }

        private static List<GameObject> LoadPrefabs(string folderPath)
        {
            List<GameObject> list = new List<GameObject>();
            if (!AssetDatabase.IsValidFolder(folderPath)) return list;

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) list.Add(prefab);
            }
            return list;
        }

        private static TerrainLayer GetOrCreateMountainRockLayer()
        {
            const string layerPath = "Assets/Scenes/MountainRock.terrainlayer";
            TerrainLayer existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (existing != null) return existing;

            const string texPath = "Assets/Scenes/MountainRockTex.png";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = new Texture2D(64, 64);
                Color[] pixels = new Color[64 * 64];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float shade = 0.80f + (i % 11) * 0.02f;
                    pixels[i] = new Color(0.28f * shade, 0.29f * shade, 0.32f * shade, 1f);
                }
                tex.SetPixels(pixels);
                tex.Apply();
                System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            TerrainLayer layer = new TerrainLayer
            {
                diffuseTexture = tex,
                tileSize = new Vector2(14f, 14f)
            };
            AssetDatabase.CreateAsset(layer, layerPath);
            return layer;
        }

        private static TerrainLayer GetOrCreateFallbackGrassLayer()
        {
            const string layerPath = "Assets/Scenes/FantasyGrass.terrainlayer";
            TerrainLayer existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (existing != null) return existing;

            const string texPath = "Assets/Scenes/FantasyGrassTex.png";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = new Texture2D(64, 64);
                Color[] pixels = new Color[64 * 64];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float shade = 0.92f + (i % 7) * 0.015f;
                    pixels[i] = new Color(0.24f * shade, 0.48f * shade, 0.20f * shade, 1f);
                }
                tex.SetPixels(pixels);
                tex.Apply();
                System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            TerrainLayer layer = new TerrainLayer
            {
                diffuseTexture = tex,
                tileSize = new Vector2(12f, 12f)
            };
            AssetDatabase.CreateAsset(layer, layerPath);
            return layer;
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
    }
}
