using AMI.Players;
using AMI.Sessions;
using AMI.Targets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AMI.EditorTools
{
    /// <summary>Menu tool: AMI > Build Shooter Figure. Builds the figure from primitives, with an aimable arm.</summary>
    public static class ShooterFigureBuilder
    {
        private const string RootName = "Shooter_Placeholder";
        private const string FigureName = "Figure";
        private const string MaterialFolder = "Assets/_Project/Materials";

        [MenuItem("AMI/Build Shooter Figure")]
        public static void Build()
        {
            GameObject root = GameObject.Find(RootName);
            if (root == null)
            {
                EditorUtility.DisplayDialog("Shooter figure", "There is no object named '" + RootName + "' in the open scene.", "OK");
                return;
            }

            Transform muzzle = FindDeep(root.transform, "Muzzle");
            if (muzzle == null)
            {
                EditorUtility.DisplayDialog("Shooter figure", "'" + RootName + "' needs a child object named 'Muzzle'.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build shooter figure");
            int undoGroup = Undo.GetCurrentGroup();

            // Hide the old capsule (switched off, not deleted).
            MeshRenderer oldRenderer = root.GetComponent<MeshRenderer>();
            if (oldRenderer != null)
            {
                Undo.RecordObject(oldRenderer, "Hide capsule");
                oldRenderer.enabled = false;
            }

            // Rebuild from scratch: first move the Muzzle out of the old figure so it is not destroyed with it.
            if (muzzle.parent != root.transform) Undo.SetTransformParent(muzzle, root.transform, "Release muzzle");
            Transform existing = root.transform.Find(FigureName);
            if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

            Material body = GetMaterial("Mat_FigureBody", new Color(0.15f, 0.35f, 0.75f));
            Material legs = GetMaterial("Mat_FigureLegs", new Color(0.12f, 0.12f, 0.16f));
            Material skin = GetMaterial("Mat_FigureSkin", new Color(0.95f, 0.78f, 0.62f));
            Material hat = GetMaterial("Mat_FigureHat", new Color(0.1f, 0.1f, 0.12f));
            Material hatBand = GetMaterial("Mat_FigureHatBand", new Color(0.8f, 0.15f, 0.15f));
            Material gun = GetMaterial("Mat_FigureGun", new Color(0.2f, 0.2f, 0.22f));

            GameObject figure = new GameObject(FigureName);
            Undo.RegisterCreatedObjectUndo(figure, "Create figure");
            figure.transform.SetParent(root.transform, false);
            Transform f = figure.transform;

            // The root is at y = 1, so the ground is at local y = -1. The figure faces +Z (toward the target).
            Part(f, "LegLeft", PrimitiveType.Capsule, new Vector3(-0.17f, -0.65f, 0f), new Vector3(0.22f, 0.35f, 0.22f), Vector3.zero, legs);
            Part(f, "LegRight", PrimitiveType.Capsule, new Vector3(0.17f, -0.65f, 0f), new Vector3(0.22f, 0.35f, 0.22f), Vector3.zero, legs);
            Part(f, "Body", PrimitiveType.Capsule, new Vector3(0f, -0.05f, 0f), new Vector3(0.6f, 0.45f, 0.4f), Vector3.zero, body);
            Part(f, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.65f, 0f), new Vector3(0.5f, 0.5f, 0.5f), Vector3.zero, skin);
            Part(f, "HatBrim", PrimitiveType.Cylinder, new Vector3(0f, 0.88f, 0f), new Vector3(0.7f, 0.02f, 0.7f), Vector3.zero, hat);
            Part(f, "HatCrown", PrimitiveType.Cylinder, new Vector3(0f, 1.05f, 0f), new Vector3(0.4f, 0.17f, 0.4f), Vector3.zero, hat);
            Part(f, "HatBand", PrimitiveType.Cylinder, new Vector3(0f, 0.93f, 0f), new Vector3(0.41f, 0.03f, 0.41f), Vector3.zero, hatBand);
            Part(f, "ArmLeft", PrimitiveType.Capsule, new Vector3(-0.4f, -0.05f, 0f), new Vector3(0.14f, 0.3f, 0.14f), Vector3.zero, body);

            // Shoulder pivot: everything on the aiming arm hangs below it and rotates together.
            GameObject pivotObject = new GameObject("ArmPivot");
            Undo.RegisterCreatedObjectUndo(pivotObject, "Create arm pivot");
            Transform pivot = pivotObject.transform;
            pivot.SetParent(f, false);
            pivot.localPosition = new Vector3(0.28f, 0.12f, 0f);

            Part(pivot, "ArmRight", PrimitiveType.Capsule, new Vector3(0f, 0f, 0.3f), new Vector3(0.14f, 0.3f, 0.14f), new Vector3(90f, 0f, 0f), body);
            Part(pivot, "Hand", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.62f), new Vector3(0.14f, 0.14f, 0.14f), Vector3.zero, skin);
            Part(pivot, "Pistol", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.78f), new Vector3(0.07f, 0.12f, 0.36f), Vector3.zero, gun);

            // Bullets leave from the tip of the pistol and move with the arm.
            Undo.SetTransformParent(muzzle, pivot, "Attach muzzle to arm");
            muzzle.localPosition = new Vector3(0f, 0.04f, 0.97f);
            muzzle.localRotation = Quaternion.identity;

            // Add the aim script to the shooter and connect it.
            ShooterAimController aim = root.GetComponent<ShooterAimController>();
            if (aim == null) aim = Undo.AddComponent<ShooterAimController>(root);

            SerializedObject serialized = new SerializedObject(aim);
            serialized.FindProperty("armPivot").objectReferenceValue = pivot;
            serialized.FindProperty("session").objectReferenceValue = Object.FindFirstObjectByType<SessionManager>();
            serialized.FindProperty("target").objectReferenceValue = Object.FindFirstObjectByType<CircleTarget>();
            serialized.ApplyModifiedProperties();

            if (Object.FindFirstObjectByType<SessionManager>() == null || Object.FindFirstObjectByType<CircleTarget>() == null)
            {
                Debug.LogWarning("[Figure] Could not find the SessionManager or the CircleTarget. Assign them on ShooterAimController by hand.");
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("[Figure] Shooter figure built with an aiming arm. Press Ctrl+S to save the scene.");
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            return null;
        }

        private static void Part(Transform parent, string name, PrimitiveType type, Vector3 position,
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

            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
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
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}