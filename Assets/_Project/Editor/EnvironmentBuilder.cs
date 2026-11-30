using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AMI.EditorTools
{
    /// <summary>Menu tools: AMI > Build Environment / Remove Environment. Visual scenery only, built from primitives.</summary>
    public static class EnvironmentBuilder
    {
        private const string RootName = "Environment";
        private const string MaterialFolder = "Assets/_Project/Materials";

        // Change this number to get a different (but still repeatable) layout.
        private const int Seed = 2026;

        private const int TreeCount = 55;
        private const int BushCount = 28;
        private const int RockCount = 18;

        private struct Spot
        {
            public Vector2 Position;
            public float Radius;
        }

        private sealed class Palette
        {
            public Material Grass, Path, Trunk, LeavesA, LeavesB, Bush, Rock, Wood, HillNear, HillMid, HillFar;
        }

        [MenuItem("AMI/Build Environment")]
        public static void Build()
        {
            GameObject ground = GameObject.Find("Ground");
            GameObject target = GameObject.Find("Target");
            if (ground == null || target == null)
            {
                EditorUtility.DisplayDialog("Environment", "The scene needs objects named 'Ground' and 'Target'.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build environment");
            int undoGroup = Undo.GetCurrentGroup();

            RemoveExisting();

            Palette m = new Palette
            {
                Grass = GetMaterial("Mat_Grass", new Color(0.30f, 0.52f, 0.24f)),
                Path = GetMaterial("Mat_LanePath", new Color(0.72f, 0.64f, 0.48f)),
                Trunk = GetMaterial("Mat_TreeTrunk", new Color(0.36f, 0.24f, 0.13f)),
                LeavesA = GetMaterial("Mat_TreeLeavesA", new Color(0.16f, 0.45f, 0.18f)),
                LeavesB = GetMaterial("Mat_TreeLeavesB", new Color(0.24f, 0.55f, 0.20f)),
                Bush = GetMaterial("Mat_Bush", new Color(0.20f, 0.42f, 0.16f)),
                Rock = GetMaterial("Mat_Rock", new Color(0.46f, 0.46f, 0.48f)),
                Wood = GetMaterial("Mat_FenceWood", new Color(0.50f, 0.34f, 0.18f)),
                HillNear = GetMaterial("Mat_HillNear", new Color(0.20f, 0.40f, 0.20f)),
                HillMid = GetMaterial("Mat_HillMid", new Color(0.26f, 0.45f, 0.30f)),
                HillFar = GetMaterial("Mat_HillFar", new Color(0.34f, 0.50f, 0.42f))
            };

            // Bigger green field.
            Undo.RecordObject(ground.transform, "Resize ground");
            ground.transform.localScale = new Vector3(14f, 1f, 14f);
            Renderer groundRenderer = ground.GetComponent<Renderer>();
            if (groundRenderer != null)
            {
                Undo.RecordObject(groundRenderer, "Ground material");
                groundRenderer.sharedMaterial = m.Grass;
            }

            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create environment");
            Transform r = root.transform;

            System.Random rng = new System.Random(Seed);
            List<Spot> spots = new List<Spot>();

            BuildLane(r, target.transform.position, m);
            BuildFences(r, m);
            BuildHills(r, m);
            BuildTrees(r, rng, spots, m);
            BuildBushesAndRocks(r, rng, spots, m);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("[Environment] Scenery built. Press Ctrl+S to save the scene.");
        }

        [MenuItem("AMI/Remove Environment")]
        public static void Remove()
        {
            if (RemoveExisting())
            {
                Debug.Log("[Environment] Scenery removed. The ground keeps its new size and color (use Ctrl+Z to undo that too).");
            }
        }

        // ---------- scenery parts ----------

        private static void BuildLane(Transform parent, Vector3 targetPosition, Palette m)
        {
            Part(parent, "LanePath", PrimitiveType.Cube, new Vector3(0f, 0.015f, 3.5f),
                 new Vector3(3.4f, 0.02f, 19f), Vector3.zero, m.Path);

            // A post behind the target so it does not float (it sits behind the target discs).
            float postHeight = targetPosition.y;
            Part(parent, "TargetPost", PrimitiveType.Cylinder,
                 new Vector3(targetPosition.x, postHeight * 0.5f, targetPosition.z + 0.35f),
                 new Vector3(0.14f, postHeight * 0.5f, 0.14f), Vector3.zero, m.Wood);
        }

        private static void BuildFences(Transform parent, Palette m)
        {
            foreach (float side in new[] { -8f, 8f })
            {
                string label = side < 0f ? "Left" : "Right";

                for (int i = 0; i < 10; i++)
                {
                    float z = -6f + 4f * i;
                    Part(parent, $"FencePost_{label}_{i:00}", PrimitiveType.Cube, new Vector3(side, 0.55f, z),
                         new Vector3(0.16f, 1.1f, 0.16f), Vector3.zero, m.Wood);
                }

                Part(parent, $"FenceRailLow_{label}", PrimitiveType.Cube, new Vector3(side, 0.45f, 12f),
                     new Vector3(0.08f, 0.1f, 36f), Vector3.zero, m.Wood);
                Part(parent, $"FenceRailHigh_{label}", PrimitiveType.Cube, new Vector3(side, 0.85f, 12f),
                     new Vector3(0.08f, 0.1f, 36f), Vector3.zero, m.Wood);
            }
        }

        private static void BuildHills(Transform parent, Palette m)
        {
            Part(parent, "Hill_Center", PrimitiveType.Sphere, new Vector3(-6f, 0f, 88f),
                 new Vector3(60f, 24f, 22f), Vector3.zero, m.HillNear);
            Part(parent, "Hill_Left", PrimitiveType.Sphere, new Vector3(-55f, -1f, 95f),
                 new Vector3(70f, 30f, 24f), Vector3.zero, m.HillMid);
            Part(parent, "Hill_Right", PrimitiveType.Sphere, new Vector3(58f, -2f, 100f),
                 new Vector3(80f, 34f, 26f), Vector3.zero, m.HillFar);
        }

        private static void BuildTrees(Transform parent, System.Random rng, List<Spot> spots, Palette m)
        {
            Transform group = NewGroup(parent, "Trees");

            for (int i = 0; i < TreeCount; i++)
            {
                // Outside the fence (|x| >= 10), never inside the lane in front of the camera.
                if (!TryPlace(rng, spots, 10f, 45f, -4f, 62f, 2.2f, out Vector3 position)) continue;

                float s = Rand(rng, 0.8f, 1.35f);
                Transform tree = NewGroup(group, $"Tree_{i + 1:00}");
                tree.localPosition = position;
                tree.localRotation = Quaternion.Euler(0f, Rand(rng, 0f, 360f), 0f);

                Material leaves = rng.Next(2) == 0 ? m.LeavesA : m.LeavesB;

                Part(tree, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.1f * s, 0f),
                     new Vector3(0.4f * s, 1.1f * s, 0.4f * s), Vector3.zero, m.Trunk);
                Part(tree, "LeavesLow", PrimitiveType.Sphere, new Vector3(0f, 2.9f * s, 0f),
                     new Vector3(2.5f * s, 2.2f * s, 2.5f * s), Vector3.zero, leaves);
                Part(tree, "LeavesTop", PrimitiveType.Sphere, new Vector3(0.15f * s, 4.1f * s, 0.1f * s),
                     new Vector3(1.8f * s, 1.6f * s, 1.8f * s), Vector3.zero, leaves);
            }
        }

        private static void BuildBushesAndRocks(Transform parent, System.Random rng, List<Spot> spots, Palette m)
        {
            Transform bushes = NewGroup(parent, "Bushes");
            for (int i = 0; i < BushCount; i++)
            {
                bool insideFence = i < BushCount / 2;
                float minX = insideFence ? 5.8f : 8.8f;
                float maxX = insideFence ? 7.3f : 32f;
                float maxZ = insideFence ? 28f : 45f;

                if (!TryPlace(rng, spots, minX, maxX, -4f, maxZ, 0.7f, out Vector3 position)) continue;

                float s = Rand(rng, 0.7f, 1.3f);
                Transform bush = NewGroup(bushes, $"Bush_{i + 1:00}");
                bush.localPosition = position;

                Part(bush, "BushA", PrimitiveType.Sphere, new Vector3(0f, 0.35f * s, 0f),
                     new Vector3(1.0f * s, 0.8f * s, 1.0f * s), Vector3.zero, m.Bush);
                Part(bush, "BushB", PrimitiveType.Sphere, new Vector3(0.4f * s, 0.28f * s, 0.2f * s),
                     new Vector3(0.7f * s, 0.56f * s, 0.7f * s), Vector3.zero, m.Bush);
            }

            Transform rocks = NewGroup(parent, "Rocks");
            for (int i = 0; i < RockCount; i++)
            {
                bool insideFence = i < RockCount / 3;
                float minX = insideFence ? 5.8f : 8.8f;
                float maxX = insideFence ? 7.3f : 30f;
                float maxZ = insideFence ? 28f : 40f;

                if (!TryPlace(rng, spots, minX, maxX, -4f, maxZ, 0.8f, out Vector3 position)) continue;

                Vector3 size = new Vector3(Rand(rng, 0.5f, 1.4f), Rand(rng, 0.35f, 0.8f), Rand(rng, 0.5f, 1.2f));
                Part(rocks, $"Rock_{i + 1:00}", PrimitiveType.Sphere, position + new Vector3(0f, size.y * 0.3f, 0f),
                     size, new Vector3(Rand(rng, -8f, 8f), Rand(rng, 0f, 360f), Rand(rng, -8f, 8f)), m.Rock);
            }
        }

        // ---------- helpers ----------

        private static bool TryPlace(System.Random rng, List<Spot> spots, float minAbsX, float maxAbsX,
                                     float minZ, float maxZ, float radius, out Vector3 position)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                float x = Rand(rng, minAbsX, maxAbsX);
                if (rng.Next(2) == 0) x = -x;
                float z = Rand(rng, minZ, maxZ);
                Vector2 candidate = new Vector2(x, z);

                bool free = true;
                for (int i = 0; i < spots.Count; i++)
                {
                    if (Vector2.Distance(candidate, spots[i].Position) < radius + spots[i].Radius)
                    {
                        free = false;
                        break;
                    }
                }
                if (!free) continue;

                spots.Add(new Spot { Position = candidate, Radius = radius });
                position = new Vector3(x, 0f, z);
                return true;
            }

            position = default;
            return false;
        }

        private static float Rand(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private static bool RemoveExisting()
        {
            GameObject existing = GameObject.Find(RootName);
            if (existing == null) return false;

            Undo.DestroyObjectImmediate(existing);
            return true;
        }

        private static Transform NewGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            return go.transform;
        }

        private static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 position,
                                       Vector3 scale, Vector3 euler, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;

            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);

            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.isStatic = true;
            return go;
        }

        private static Material GetMaterial(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.1f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.1f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}