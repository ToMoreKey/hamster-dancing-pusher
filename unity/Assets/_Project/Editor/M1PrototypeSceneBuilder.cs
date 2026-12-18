#if UNITY_EDITOR
using System.IO;
using HamsterPusher.Config;
using HamsterPusher.Core;
using HamsterPusher.Lottery;
using HamsterPusher.Mechanics;
using HamsterPusher.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HamsterPusher.Editor
{
    public static class M1PrototypeSceneBuilder
    {
        private const string RootPath = "Assets/_Project";
        private const string ConfigDir = RootPath + "/Config";
        private const string MaterialDir = RootPath + "/Materials";
        private const string MeshDir = RootPath + "/Meshes";
        private const string PrefabDir = RootPath + "/Prefabs";
        private const string SceneDir = RootPath + "/Scenes";
        private const string ScenePath = SceneDir + "/M1_PhysicsPrototype.unity";

        private const int LayerCoin = 8;
        private const int LayerPusher = 9;
        private const int LayerStage = 10;
        private const int LayerTrigger = 11;

        [MenuItem("HamsterPusher/Setup M1 Physics Prototype")]
        public static void BuildM1Prototype()
        {
            EnsureFolders();
            ConfigureLayerCollisionMatrix();

            // 1. Physics Materials (Unity 6 PhysicsMaterial API)
            var pmCoin = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_Coin.physicMaterial", 0.18f, 0.20f, 0.02f);
            var pmPusher = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_Pusher.physicMaterial", 0.52f, 0.58f, 0.0f);
            var pmStage = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_Stage.physicMaterial", 0.34f, 0.40f, 0.02f);

            // 2. URP Materials (GPU Instancing enabled)
            var matCoinNormal = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_CoinNormal.mat", new Color(0.95f, 0.78f, 0.22f), 0.75f, 0.65f);
            var matCoinHigh = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_CoinHighValue.mat", new Color(0.90f, 0.22f, 0.30f), 0.80f, 0.70f);
            var matPusher = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Pusher.mat", new Color(0.24f, 0.48f, 0.78f), 0.2f, 0.45f);
            var matStage = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Stage.mat", new Color(0.18f, 0.22f, 0.28f), 0.1f, 0.35f);
            var matWall = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Wall.mat", new Color(0.32f, 0.36f, 0.44f), 0.15f, 0.3f);
            var matChucker = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Chucker.mat", new Color(0.15f, 0.90f, 0.85f), 0.1f, 0.6f);
            var matHamsterStage = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_HamsterStage.mat", new Color(0.92f, 0.62f, 0.25f), 0.1f, 0.35f);
            var matNozzle = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Nozzle.mat", new Color(0.95f, 0.35f, 0.20f), 0.2f, 0.5f);

            // 3. Config ScriptableObjects
            var pusherConfig = LoadOrCreateAsset<PusherConfig>(ConfigDir + "/PusherConfig.asset");
            var coinConfig = LoadOrCreateAsset<CoinPhysicsConfig>(ConfigDir + "/CoinPhysicsConfig.asset");

            // 4. Procedural 16-segment Coin Mesh & Prefabs
            var coinMesh = CreateOrUpdateCoinMesh(MeshDir + "/CoinMesh_16Seg.asset", radius: 0.28f, height: 0.085f, segments: 16);
            var normalCoinPrefab = CreateCoinPrefab(PrefabDir + "/Coin_Normal.prefab", coinMesh, matCoinNormal, pmCoin, 1, false, 1.0f);
            var highCoinPrefab = CreateCoinPrefab(PrefabDir + "/Coin_HighValue.prefab", coinMesh, matCoinHigh, pmCoin, 10, true, 1.12f);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 5. Build M1_PhysicsPrototype Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (Landscape framing for 2-tier pusher + rear hamster stage)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.15f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 6.8f, -8.4f);
            camGo.transform.rotation = Quaternion.Euler(36f, 0f, 0f);

            // Lighting
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -25f, 0f);

            // Core Managers
            var managersRoot = new GameObject("--- Managers ---");
            var sessionState = managersRoot.AddComponent<GameSessionState>();
            var coinPool = managersRoot.AddComponent<CoinPool>();
            var densityOptimizer = managersRoot.AddComponent<CoinDensityOptimizer>();
            var debugHud = managersRoot.AddComponent<PrototypeDebugHud>();

            var coinContainer = new GameObject("CoinPoolContainer");

            // 2-Tier Pusher Machine Root
            var machineRoot = new GameObject("PusherMachine_2Tier");
            var pusherController = machineRoot.AddComponent<TwoTierPusherController>();

            // Lower Table (Static Base Table with front drop edge at z = -3.3)
            var lowerTable = CreateBox("LowerTable_Base", machineRoot.transform,
                new Vector3(0f, -0.25f, -0.6f), new Vector3(6.6f, 0.5f, 5.4f),
                matStage, pmStage, LayerStage, addKinematicRb: true);

            // Upper Pusher Table (Moves along -Z to push coins onto lower table)
            var upperPusher = CreateBox("UpperPusher_Moving", machineRoot.transform,
                new Vector3(0f, 0.50f, 2.2f), new Vector3(6.2f, 1.0f, 3.8f),
                matPusher, pmPusher, LayerPusher, addKinematicRb: true);

            // Backboard & Rear Hamster Dance Stage Placeholder
            CreateBox("Backboard", machineRoot.transform,
                new Vector3(0f, 2.6f, 4.15f), new Vector3(6.8f, 4.2f, 0.3f),
                matWall, pmStage, LayerStage);

            var hamsterStage = CreateBox("HamsterDanceStage_Placeholder", machineRoot.transform,
                new Vector3(0f, 2.6f, 5.1f), new Vector3(4.8f, 0.4f, 1.8f),
                matHamsterStage, pmStage, LayerStage);

            // Side Walls (leave front side-out gaps near z = -3.3..-1.9)
            CreateBox("SideWall_Left_Rear", machineRoot.transform,
                new Vector3(-3.35f, 1.5f, 1.3f), new Vector3(0.3f, 3.2f, 5.8f),
                matWall, pmStage, LayerStage);
            CreateBox("SideWall_Right_Rear", machineRoot.transform,
                new Vector3(3.35f, 1.5f, 1.3f), new Vector3(0.3f, 3.2f, 5.8f),
                matWall, pmStage, LayerStage);

            // Front Side-Out Deflectors (low rails so some coins fall off sides)
            CreateBox("SideRail_Left_Front", machineRoot.transform,
                new Vector3(-3.35f, 0.08f, -2.45f), new Vector3(0.25f, 0.16f, 1.7f),
                matWall, pmStage, LayerStage);
            CreateBox("SideRail_Right_Front", machineRoot.transform,
                new Vector3(3.35f, 0.08f, -2.45f), new Vector3(0.25f, 0.16f, 1.7f),
                matWall, pmStage, LayerStage);

            // Chucker Gate (Center of lower table near front edge)
            var chuckerGo = new GameObject("ChuckerGate_Center");
            chuckerGo.transform.SetParent(machineRoot.transform);
            chuckerGo.transform.position = new Vector3(0f, 0.20f, -2.65f);
            chuckerGo.layer = LayerTrigger;
            var chuckerBox = chuckerGo.AddComponent<BoxCollider>();
            chuckerBox.isTrigger = true;
            chuckerBox.size = new Vector3(1.1f, 0.45f, 0.35f);
            var chuckerGate = chuckerGo.AddComponent<ChuckerGate>();

            // Chucker visual pillars (non-colliding visual markers)
            CreateVisualBox("ChuckerPillar_L", chuckerGo.transform, new Vector3(-0.62f, 0.18f, 0f), new Vector3(0.12f, 0.48f, 0.18f), matChucker);
            CreateVisualBox("ChuckerPillar_R", chuckerGo.transform, new Vector3(0.62f, 0.18f, 0f), new Vector3(0.12f, 0.48f, 0.18f), matChucker);
            CreateVisualBox("ChuckerArch_Top", chuckerGo.transform, new Vector3(0f, 0.44f, 0f), new Vector3(1.36f, 0.10f, 0.18f), matChucker);

            // Coin Collector Zones
            var winZone = CreateTriggerZone("Collector_PlayerWin", machineRoot.transform,
                new Vector3(0f, -1.4f, -4.3f), new Vector3(7.4f, 0.8f, 2.2f),
                CoinCollectorZone.CollectorZoneType.PlayerWin, coinPool, sessionState);

            CreateTriggerZone("Collector_SideOut_Left", machineRoot.transform,
                new Vector3(-4.6f, -1.4f, -1.6f), new Vector3(2.2f, 1.2f, 6.2f),
                CoinCollectorZone.CollectorZoneType.SideOut, coinPool, sessionState);

            CreateTriggerZone("Collector_SideOut_Right", machineRoot.transform,
                new Vector3(4.6f, -1.4f, -1.6f), new Vector3(2.2f, 1.2f, 6.2f),
                CoinCollectorZone.CollectorZoneType.SideOut, coinPool, sessionState);

            CreateTriggerZone("Collector_SafetyFloor", machineRoot.transform,
                new Vector3(0f, -4.0f, 0f), new Vector3(20f, 0.8f, 20f),
                CoinCollectorZone.CollectorZoneType.SideOut, coinPool, sessionState);

            // Coin Launcher (Top swinging nozzle)
            var launcherGo = new GameObject("CoinLauncher");
            launcherGo.transform.SetParent(machineRoot.transform);
            launcherGo.transform.position = new Vector3(0f, 3.6f, 3.35f);
            var nozzleVisual = CreateVisualBox("NozzleVisual", launcherGo.transform, Vector3.zero, new Vector3(0.55f, 0.35f, 0.55f), matNozzle);
            var coinLauncher = launcherGo.AddComponent<CoinLauncher>();

            // Coin Payout Shooter (Top chute for win payouts)
            var payoutGo = new GameObject("CoinPayoutShooter");
            payoutGo.transform.SetParent(machineRoot.transform);
            payoutGo.transform.position = new Vector3(0f, 3.9f, 3.45f);
            var payoutShooter = payoutGo.AddComponent<CoinPayoutShooter>();

            // 6. Wire Serialized References via SerializedObject
            SetField(coinPool, "config", coinConfig);
            SetField(coinPool, "normalCoinPrefab", normalCoinPrefab);
            SetField(coinPool, "highValueCoinPrefab", highCoinPrefab);
            SetField(coinPool, "poolContainer", coinContainer.transform);

            SetField(pusherController, "config", pusherConfig);
            SetField(pusherController, "upperPusherBody", upperPusher.GetComponent<Rigidbody>());
            SetField(pusherController, "lowerPusherBody", lowerTable.GetComponent<Rigidbody>());

            SetField(coinLauncher, "config", coinConfig);
            SetField(coinLauncher, "coinPool", coinPool);
            SetField(coinLauncher, "sessionState", sessionState);
            SetField(coinLauncher, "nozzleVisual", nozzleVisual.transform);
            SetField(coinLauncher, "mainCamera", cam);

            SetField(payoutShooter, "config", coinConfig);
            SetField(payoutShooter, "coinPool", coinPool);
            SetField(payoutShooter, "chuteOrigin", payoutGo.transform);

            SetField(densityOptimizer, "config", coinConfig);
            SetField(densityOptimizer, "coinPool", coinPool);

            SetField(chuckerGate, "sessionState", sessionState);
            SetField(chuckerGate, "payoutShooter", payoutShooter);

            SetField(debugHud, "sessionState", sessionState);
            SetField(debugHud, "coinPool", coinPool);
            SetField(debugHud, "payoutShooter", payoutShooter);
            SetField(debugHud, "densityOptimizer", densityOptimizer);

            // Unused variable suppression
            _ = hamsterStage;
            _ = winZone;

            // Save Scene & Register in Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[HamsterPusher] M1_PhysicsPrototype scene and assets created successfully at: " + ScenePath);
            EditorUtility.DisplayDialog(
                "M1 Physics Prototype Setup Complete",
                "M1_PhysicsPrototype シーン・Prefab・Config・Physics設定の生成が完了しました。\nそのまま Play ボタンで物理プロトタイプをテストできます！",
                "OK"
            );
        }

        private static void EnsureFolders()
        {
            string[] dirs = { RootPath, ConfigDir, MaterialDir, MeshDir, PrefabDir, SceneDir };
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
            }
            AssetDatabase.Refresh();
        }

        private static void ConfigureLayerCollisionMatrix()
        {
            // Trigger は Coin のみ検知し、Pusher / Stage / Trigger 同士は衝突させない
            Physics.IgnoreLayerCollision(LayerTrigger, LayerTrigger, true);
            Physics.IgnoreLayerCollision(LayerTrigger, LayerPusher, true);
            Physics.IgnoreLayerCollision(LayerTrigger, LayerStage, true);
            Physics.IgnoreLayerCollision(LayerTrigger, LayerCoin, false);

            // Pusher と Stage は Kinematic / Static 同士なので衝突判定を除外
            Physics.IgnoreLayerCollision(LayerPusher, LayerStage, true);
            Physics.IgnoreLayerCollision(LayerPusher, LayerPusher, true);
            Physics.IgnoreLayerCollision(LayerStage, LayerStage, true);

            // Coin は Coin / Pusher / Stage / Trigger と衝突
            Physics.IgnoreLayerCollision(LayerCoin, LayerCoin, false);
            Physics.IgnoreLayerCollision(LayerCoin, LayerPusher, false);
            Physics.IgnoreLayerCollision(LayerCoin, LayerStage, false);
        }

        private static PhysicsMaterial CreateOrUpdatePhysicsMaterial(string path, float dynFriction, float statFriction, float bounciness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial();
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.dynamicFriction = dynFriction;
            mat.staticFriction = statFriction;
            mat.bounciness = bounciness;
            mat.frictionCombine = PhysicsMaterialCombine.Average;
            mat.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateUrpMaterial(string path, Color baseColor, float metallic, float smoothness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static T LoadOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Mesh CreateOrUpdateCoinMesh(string path, float radius, float height, int segments)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh { name = "CoinMesh_16Seg" };
            }
            else
            {
                mesh.Clear();
            }

            float halfH = height * 0.5f;
            int vertCount = (segments + 1) * 2 + segments * 4;
            var vertices = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var triangles = new int[segments * 12];

            int v = 0;
            int t = 0;

            // Top cap
            int topCenter = v;
            vertices[v] = new Vector3(0f, halfH, 0f);
            normals[v] = Vector3.up;
            v++;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                vertices[v] = new Vector3(Mathf.Cos(angle) * radius, halfH, Mathf.Sin(angle) * radius);
                normals[v] = Vector3.up;
                v++;
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles[t++] = topCenter;
                triangles[t++] = topCenter + 1 + next;
                triangles[t++] = topCenter + 1 + i;
            }

            // Bottom cap
            int bottomCenter = v;
            vertices[v] = new Vector3(0f, -halfH, 0f);
            normals[v] = Vector3.down;
            v++;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                vertices[v] = new Vector3(Mathf.Cos(angle) * radius, -halfH, Mathf.Sin(angle) * radius);
                normals[v] = Vector3.down;
                v++;
            }
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles[t++] = bottomCenter;
                triangles[t++] = bottomCenter + 1 + i;
                triangles[t++] = bottomCenter + 1 + next;
            }

            // Side faces
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = (((i + 1) % segments) / (float)segments) * Mathf.PI * 2f;
                Vector3 n0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 n1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                int i0 = v;
                vertices[v] = new Vector3(n0.x * radius, halfH, n0.z * radius); normals[v] = n0; v++;
                vertices[v] = new Vector3(n1.x * radius, halfH, n1.z * radius); normals[v] = n1; v++;
                vertices[v] = new Vector3(n0.x * radius, -halfH, n0.z * radius); normals[v] = n0; v++;
                vertices[v] = new Vector3(n1.x * radius, -halfH, n1.z * radius); normals[v] = n1; v++;

                triangles[t++] = i0 + 1;
                triangles[t++] = i0;
                triangles[t++] = i0 + 2;
                triangles[t++] = i0 + 1;
                triangles[t++] = i0 + 2;
                triangles[t++] = i0 + 3;
            }

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            if (isNew)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static CoinEntity CreateCoinPrefab(
            string path, Mesh mesh, Material mat, PhysicsMaterial physMat,
            int value, bool isHighValue, float scaleMultiplier)
        {
            var temp = new GameObject(Path.GetFileNameWithoutExtension(path));
            temp.layer = LayerCoin;
            temp.transform.localScale = Vector3.one * scaleMultiplier;

            var mf = temp.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = temp.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            var mc = temp.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = true;
            mc.sharedMaterial = physMat;

            var rb = temp.AddComponent<Rigidbody>();
            rb.mass = isHighValue ? 1.35f : 1.0f;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.25f;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

            var entity = temp.AddComponent<CoinEntity>();
            entity.ConfigureMetadata(value, isHighValue);

            var prefabGo = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefabGo.GetComponent<CoinEntity>();
        }

        private static GameObject CreateBox(
            string name, Transform parent, Vector3 pos, Vector3 scale,
            Material mat, PhysicsMaterial physMat, int layer, bool addKinematicRb = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.layer = layer;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;

            var col = go.GetComponent<BoxCollider>();
            if (col != null) col.sharedMaterial = physMat;

            if (addKinematicRb)
            {
                var rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            return go;
        }

        private static GameObject CreateVisualBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;

            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;

            return go;
        }

        private static CoinCollectorZone CreateTriggerZone(
            string name, Transform parent, Vector3 pos, Vector3 size,
            CoinCollectorZone.CollectorZoneType zoneType, CoinPool coinPool, GameSessionState sessionState)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.layer = LayerTrigger;

            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;

            var zone = go.AddComponent<CoinCollectorZone>();
            SetField(zone, "zoneType", (int)zoneType);
            SetField(zone, "coinPool", coinPool);
            SetField(zone, "sessionState", sessionState);
            return zone;
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(Object target, string fieldName, int enumValue)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.enumValueIndex = enumValue;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void RegisterSceneInBuildSettings(string scenePath)
        {
            var existing = EditorBuildSettings.scenes;
            foreach (var s in existing)
            {
                if (s.path == scenePath) return;
            }

            var updated = new EditorBuildSettingsScene[existing.Length + 1];
            updated[0] = new EditorBuildSettingsScene(scenePath, true);
            for (int i = 0; i < existing.Length; i++)
            {
                updated[i + 1] = existing[i];
            }
            EditorBuildSettings.scenes = updated;
        }
    }
}
#endif
