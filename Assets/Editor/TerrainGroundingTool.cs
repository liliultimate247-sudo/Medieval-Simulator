using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MedievalSimulator.EditorTools
{
    /// <summary>
    /// Grounds all trees, rocks, shrubs, plants, mushrooms, and buildings firmly onto Terrain,
    /// clears obstacles from bridges, and adds solid colliders to trees, rocks, and buildings.
    /// </summary>
    public static class TerrainGroundingTool
    {
        private const string MainGamePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Medieval Simulator/Fix Floating Objects in MainGame")]
        public static void FixFloatingObjectsInMainGame()
        {
            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null)
            {
                Debug.LogError("[Medieval Simulator] No active Terrain found in MainGame.unity.");
                return;
            }

            int fixedCount = 0;
            fixedCount += GroundHierarchyGroup(GameObject.Find("PolytopeFantasyEnvironment"), terrain);
            fixedCount += GroundHierarchyGroup(GameObject.Find("EastFantasyForest"), terrain);
            fixedCount += GroundHierarchyGroup(GameObject.Find("FantasyWaterfrontDecor"), terrain);

            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Medieval Simulator] Grounded {fixedCount} environment objects onto Terrain in MainGame.unity.");
        }

        [MenuItem("Medieval Simulator/Fix Bridge Obstacles & Add Colliders")]
        public static void FixBridgeObstaclesAndCollidersMenu()
        {
            Scene scene = EditorSceneManager.OpenScene(MainGamePath, OpenSceneMode.Single);
            ApplyBridgeClearanceAndColliders();
            EditorSceneManager.SaveScene(scene, MainGamePath);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyBridgeClearanceAndColliders()
        {
            int removed = ClearBridgeObstacles();
            int collidersAdded = AddCollidersToEnvironment();
            Debug.Log($"[Medieval Simulator] Cleared {removed} obstacle(s) near bridges and added {collidersAdded} collider(s) to trees/rocks/buildings.");
        }

        private static int ClearBridgeObstacles()
        {
            GameObject bridgeGroup = GameObject.Find("RiverBridges");
            if (bridgeGroup == null) return 0;

            List<Bounds> bridgeZones = new List<Bounds>();
            for (int i = 0; i < bridgeGroup.transform.childCount; i++)
            {
                Transform bridge = bridgeGroup.transform.GetChild(i);
                Renderer[] renderers = bridge.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;

                Bounds b = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);
                b.Expand(new Vector3(4.5f, 10f, 4.5f));
                bridgeZones.Add(b);
            }

            if (bridgeZones.Count == 0) return 0;

            int removed = 0;
            string[] groupNames = { "PolytopeFantasyEnvironment", "EastFantasyForest", "FantasyWaterfrontDecor" };
            foreach (string groupName in groupNames)
            {
                GameObject root = GameObject.Find(groupName);
                if (root == null) continue;

                List<GameObject> toDelete = new List<GameObject>();
                for (int i = 0; i < root.transform.childCount; i++)
                {
                    Transform category = root.transform.GetChild(i);
                    for (int j = 0; j < category.childCount; j++)
                    {
                        GameObject prop = category.GetChild(j).gameObject;
                        Vector3 p = prop.transform.position;
                        foreach (Bounds zone in bridgeZones)
                        {
                            if (p.x >= zone.min.x && p.x <= zone.max.x && p.z >= zone.min.z && p.z <= zone.max.z)
                            {
                                toDelete.Add(prop);
                                break;
                            }
                        }
                    }
                }

                foreach (GameObject go in toDelete)
                {
                    Object.DestroyImmediate(go);
                    removed++;
                }
            }

            return removed;
        }

        private static int AddCollidersToEnvironment()
        {
            int added = 0;
            string[] groupNames = { "PolytopeFantasyEnvironment", "EastFantasyForest", "FantasyWaterfrontDecor" };

            foreach (string groupName in groupNames)
            {
                GameObject root = GameObject.Find(groupName);
                if (root == null) continue;

                for (int i = 0; i < root.transform.childCount; i++)
                {
                    Transform category = root.transform.GetChild(i);
                    string catName = category.name.ToLowerInvariant();

                    for (int j = 0; j < category.childCount; j++)
                    {
                        GameObject prop = category.GetChild(j).gameObject;
                        bool isTree = catName.Contains("tree") || prop.name.ToLowerInvariant().Contains("tree");
                        bool isRock = catName.Contains("rock") || prop.name.ToLowerInvariant().Contains("rock") || prop.name.ToLowerInvariant().Contains("menhir");
                        bool isVillage = catName.Contains("village");

                        if (isTree)
                        {
                            if (prop.GetComponentInChildren<Collider>() == null)
                            {
                                CapsuleCollider col = prop.AddComponent<CapsuleCollider>();
                                Renderer[] renderers = prop.GetComponentsInChildren<Renderer>();
                                if (renderers.Length > 0)
                                {
                                    Bounds b = renderers[0].bounds;
                                    for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);
                                    float worldRadius = Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.22f, 0.30f, 0.70f);
                                    float scaleXZ = Mathf.Max(0.01f, Mathf.Max(prop.transform.lossyScale.x, prop.transform.lossyScale.z));
                                    float scaleY = Mathf.Max(0.01f, prop.transform.lossyScale.y);
                                    col.radius = worldRadius / scaleXZ;
                                    col.height = Mathf.Max(2.5f, b.size.y * 0.65f) / scaleY;
                                    col.center = new Vector3(0f, col.height * 0.45f, 0f);
                                }
                                else
                                {
                                    col.radius = 0.45f;
                                    col.height = 4f;
                                    col.center = new Vector3(0f, 2f, 0f);
                                }
                                added++;
                            }
                        }
                        else if (isRock || isVillage)
                        {
                            foreach (MeshFilter mf in prop.GetComponentsInChildren<MeshFilter>())
                            {
                                if (mf.GetComponent<Collider>() == null && mf.sharedMesh != null)
                                {
                                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                                    mc.convex = isRock;
                                    added++;
                                }
                            }
                        }
                    }
                }
            }

            return added;
        }

        private static int GroundHierarchyGroup(GameObject root, Terrain terrain)
        {
            if (root == null) return 0;

            int count = 0;
            // Each child of root is a category group (Trees, Rocks, ForestTrees, MedievalVillage, etc.)
            for (int i = 0; i < root.transform.childCount; i++)
            {
                Transform category = root.transform.GetChild(i);
                string catName = category.name.ToLowerInvariant();

                float sink = 0.12f;
                if (catName.Contains("tree") || catName.Contains("rock") || catName.Contains("village"))
                {
                    sink = 0.28f;
                }
                else if (catName.Contains("shrub"))
                {
                    sink = 0.15f;
                }
                else if (catName.Contains("plant") || catName.Contains("flower") || catName.Contains("mushroom"))
                {
                    sink = 0.06f;
                }

                for (int j = 0; j < category.childCount; j++)
                {
                    GameObject prop = category.GetChild(j).gameObject;
                    SnapObjectToTerrain(prop, terrain, sink);
                    count++;
                }
            }

            return count;
        }

        public static void SnapObjectToTerrain(GameObject obj, Terrain terrain, float extraSink)
        {
            if (obj == null || terrain == null) return;

            Vector3 pos = obj.transform.position;
            Vector3 terrainPos = terrain.transform.position;

            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                float h = terrain.SampleHeight(pos) + terrainPos.y;
                obj.transform.position = new Vector3(pos.x, h - extraSink, pos.z);
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float pivotToBottom = pos.y - bounds.min.y;
            float footprintRadius = Mathf.Clamp(Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.65f, 0.15f, 3.5f);

            float hCenter = terrain.SampleHeight(pos) + terrainPos.y;
            float hLeft = terrain.SampleHeight(new Vector3(pos.x - footprintRadius, 0f, pos.z)) + terrainPos.y;
            float hRight = terrain.SampleHeight(new Vector3(pos.x + footprintRadius, 0f, pos.z)) + terrainPos.y;
            float hBack = terrain.SampleHeight(new Vector3(pos.x, 0f, pos.z - footprintRadius)) + terrainPos.y;
            float hFront = terrain.SampleHeight(new Vector3(pos.x, 0f, pos.z + footprintRadius)) + terrainPos.y;

            float minTerrainY = Mathf.Min(hCenter, Mathf.Min(Mathf.Min(hLeft, hRight), Mathf.Min(hBack, hFront)));
            obj.transform.position = new Vector3(pos.x, minTerrainY + pivotToBottom - extraSink, pos.z);
        }
    }
}
