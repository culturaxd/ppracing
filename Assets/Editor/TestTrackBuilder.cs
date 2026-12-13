using PPRacing.Controls;
using PPRacing.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PPRacing.EditorTools
{
    /// <summary>
    /// Menu PPRacing/...: builds a flat test ground with a simple oval track out of primitives.
    /// Materials are generated into Assets/Generated/TestTrack.
    /// </summary>
    public static class TestTrackBuilder
    {
        public const string RootName = "PPRacing_TestTrack";
        private const string MaterialFolder = "Assets/Generated/TestTrack";
        private const string SceneFolder = "Assets/Scenes";

        // Track layout (meters). Oval: two straights along X, two 180-degree corners.
        private const float StraightLength = 300f;
        private const float CornerRadius = 70f;   // centerline radius
        private const float RoadWidth = 14f;
        private const float RoadThickness = 0.2f;
        private const float RoadTopY = 0.02f;     // slightly above ground to avoid z-fighting
        private const int CornerSegments = 36;
        private const float BarrierHeight = 1f;
        private const float BarrierThickness = 0.6f;
        private const float BarrierOffset = 3f;   // run-off between road edge and barrier
        private const float GroundSize = 1000f;
        private const float SkidpadRadius = 30f;

        [MenuItem("PPRacing/Create Test Track", priority = 0)]
        public static void CreateTestTrack()
        {
            var existing = GameObject.Find(RootName);
            if (existing != null)
            {
                if (!EditorUtility.DisplayDialog("PPRacing", "Test track already exists in the scene. Replace it?", "Replace", "Cancel"))
                    return;
                Undo.DestroyObjectImmediate(existing);
            }

            var root = Build();
            Undo.RegisterCreatedObjectUndo(root, "Create Test Track");
            EnsureDirectionalLight();
            Selection.activeGameObject = root;
            EditorSceneManager.MarkSceneDirty(root.scene);
        }

        [MenuItem("PPRacing/New Test Scene", priority = 1)]
        public static void CreateTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var root = Build();
            EnsureDirectionalLight();
            CreateInputTester();

            var spawn = root.transform.Find("SpawnPoint");
            var cam = UnityEngine.Camera.main;
            if (cam != null && spawn != null)
            {
                cam.transform.position = spawn.position - spawn.forward * 12f + Vector3.up * 5f;
                cam.transform.LookAt(spawn.position + spawn.forward * 20f);
                cam.farClipPlane = 2000f;
            }

            EnsureFolder(SceneFolder);
            string path = AssetDatabase.GenerateUniqueAssetPath(SceneFolder + "/TestTrack.unity");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[PPRacing] Test scene saved: {path}");
        }

        [MenuItem("PPRacing/Create Input Tester", priority = 20)]
        public static void CreateInputTesterMenu()
        {
            var go = CreateInputTester();
            Undo.RegisterCreatedObjectUndo(go, "Create Input Tester");
            Selection.activeGameObject = go;
        }

        [MenuItem("PPRacing/Apply Recommended Time Settings", priority = 40)]
        public static void ApplyTimeSettings()
        {
            // 250 Hz physics: raycast suspension + tire model need small steps.
            Time.fixedDeltaTime = 0.004f;
            Time.maximumDeltaTime = 0.1f;
            AssetDatabase.SaveAssets();
            Debug.Log("[PPRacing] Fixed Timestep = 0.004 (250 Hz), Maximum Allowed Timestep = 0.1. " +
                      "Verify in Project Settings > Time.");
        }

        private static GameObject CreateInputTester()
        {
            var go = new GameObject("InputTester");
            go.AddComponent<VehicleInput>();
            var overlay = go.AddComponent<InputDebugOverlay>();
            var so = new SerializedObject(overlay);
            var consume = so.FindProperty("consumeShifts");
            if (consume != null)
            {
                consume.boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return go;
        }

        public static GameObject Build()
        {
            var matGround = GetMaterial("Ground", new Color(0.30f, 0.42f, 0.25f));
            var matRoad = GetMaterial("Asphalt", new Color(0.18f, 0.18f, 0.19f));
            var matBarrier = GetMaterial("Barrier", new Color(0.85f, 0.85f, 0.85f));
            var matLine = GetMaterial("Line", Color.white);
            var matCone = GetMaterial("Cone", new Color(1f, 0.45f, 0.05f));

            var root = new GameObject(RootName);
            root.isStatic = true;

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            Parent(ground, root.transform);
            ground.transform.localScale = new Vector3(GroundSize / 10f, 1f, GroundSize / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = matGround;

            var road = Group("Road", root.transform);
            var barriers = Group("Barriers", root.transform);
            float halfL = StraightLength * 0.5f;
            float roadY = RoadTopY - RoadThickness * 0.5f;
            float barrierY = BarrierHeight * 0.5f;
            float innerR = CornerRadius - RoadWidth * 0.5f - BarrierOffset - BarrierThickness * 0.5f;
            float outerR = CornerRadius + RoadWidth * 0.5f + BarrierOffset + BarrierThickness * 0.5f;

            // Straights (z = -R goes +X, z = +R goes -X)
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * CornerRadius;
                Box($"Straight_{(side < 0 ? "S" : "N")}", road, new Vector3(0f, roadY, z), Quaternion.identity,
                    new Vector3(StraightLength, RoadThickness, RoadWidth), matRoad);
                Box($"Barrier_Outer_{(side < 0 ? "S" : "N")}", barriers, new Vector3(0f, barrierY, side * outerR), Quaternion.identity,
                    new Vector3(StraightLength, BarrierHeight, BarrierThickness), matBarrier);
                Box($"Barrier_Inner_{(side < 0 ? "S" : "N")}", barriers, new Vector3(0f, barrierY, side * innerR), Quaternion.identity,
                    new Vector3(StraightLength, BarrierHeight, BarrierThickness), matBarrier);
            }

            // Corners: east (center +halfL, angles -90..90) and west (center -halfL, angles 90..270)
            BuildCorner("East", new Vector3(halfL, 0f, 0f), -90f, road, barriers, matRoad, matBarrier, roadY, barrierY, innerR, outerR);
            BuildCorner("West", new Vector3(-halfL, 0f, 0f), 90f, road, barriers, matRoad, matBarrier, roadY, barrierY, innerR, outerR);

            // Start/finish line on the south straight
            Box("StartFinishLine", road, new Vector3(0f, RoadTopY + 0.005f, -CornerRadius), Quaternion.identity,
                new Vector3(1f, 0.01f, RoadWidth), matLine, collider: false);

            // Spawn point: behind the line, facing +X
            var spawn = new GameObject("SpawnPoint");
            Parent(spawn, root.transform);
            spawn.isStatic = false;
            spawn.transform.localPosition = new Vector3(-15f, 0.5f, -CornerRadius);
            spawn.transform.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.up);

            // Infield skidpad: ring of cones (visual only) for steady-state cornering tests
            var skidpad = Group("Skidpad", root.transform);
            const int cones = 24;
            for (int i = 0; i < cones; i++)
            {
                float a = i * Mathf.PI * 2f / cones;
                var pos = new Vector3(Mathf.Cos(a) * SkidpadRadius, 0.25f, Mathf.Sin(a) * SkidpadRadius);
                var cone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cone.name = $"Cone_{i:00}";
                Object.DestroyImmediate(cone.GetComponent<Collider>());
                Parent(cone, skidpad);
                cone.transform.localPosition = pos;
                cone.transform.localScale = new Vector3(0.3f, 0.25f, 0.3f);
                cone.GetComponent<Renderer>().sharedMaterial = matCone;
            }

            // Speed bumps on the north straight to test suspension
            var bumps = Group("Bumps", root.transform);
            for (int i = 0; i < 5; i++)
            {
                var bump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bump.name = $"Bump_{i}";
                Parent(bump, bumps);
                // Cylinder axis along Z (across the road), mostly buried: ~6 cm high bump
                bump.transform.localPosition = new Vector3(-40f - i * 8f, RoadTopY - 0.24f, CornerRadius);
                bump.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                bump.transform.localScale = new Vector3(0.6f, RoadWidth * 0.5f, 0.6f);
                bump.GetComponent<Renderer>().sharedMaterial = matBarrier;
                // Replace capsule collider with a mesh collider that matches the visible shape
                Object.DestroyImmediate(bump.GetComponent<Collider>());
                bump.AddComponent<MeshCollider>();
            }

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.gameObject != spawn) t.gameObject.isStatic = true;

            return root;
        }

        private static void BuildCorner(string name, Vector3 center, float startDeg, Transform road, Transform barriers,
            Material matRoad, Material matBarrier, float roadY, float barrierY, float innerR, float outerR)
        {
            float step = 180f / CornerSegments;
            float stepRad = step * Mathf.Deg2Rad;
            float roadOuter = CornerRadius + RoadWidth * 0.5f;
            // Segment length sized for the outer edge so there are no gaps; a little overlap.
            float roadLen = 2f * roadOuter * Mathf.Tan(stepRad * 0.5f) * 1.02f;
            float outerLen = 2f * (outerR + BarrierThickness * 0.5f) * Mathf.Tan(stepRad * 0.5f) * 1.02f;
            float innerLen = 2f * (innerR + BarrierThickness * 0.5f) * Mathf.Tan(stepRad * 0.5f) * 1.02f;

            for (int i = 0; i < CornerSegments; i++)
            {
                float a = (startDeg + (i + 0.5f) * step) * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                var rot = Quaternion.LookRotation(tangent, Vector3.up);

                Box($"Corner_{name}_{i:00}", road, center + radial * CornerRadius + Vector3.up * roadY, rot,
                    new Vector3(RoadWidth, RoadThickness, roadLen), matRoad);
                Box($"Barrier_{name}_Outer_{i:00}", barriers, center + radial * outerR + Vector3.up * barrierY, rot,
                    new Vector3(BarrierThickness, BarrierHeight, outerLen), matBarrier);
                Box($"Barrier_{name}_Inner_{i:00}", barriers, center + radial * innerR + Vector3.up * barrierY, rot,
                    new Vector3(BarrierThickness, BarrierHeight, innerLen), matBarrier);
            }
        }

        private static GameObject Box(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 size,
            Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            Parent(go, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            Parent(go, parent);
            return go.transform;
        }

        private static void Parent(GameObject go, Transform parent)
        {
            go.transform.SetParent(parent, false);
        }

        private static void EnsureDirectionalLight()
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) return;

            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Undo.RegisterCreatedObjectUndo(go, "Create Directional Light");
        }

        private static Material GetMaterial(string name, Color color)
        {
            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
