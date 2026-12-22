#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using HamsterPusher.Audio;
using HamsterPusher.Config;
using HamsterPusher.Core;
using HamsterPusher.Lottery;
using HamsterPusher.Mechanics;
using HamsterPusher.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HamsterPusher.Editor
{
    public static class M1PrototypeSceneBuilder
    {
        private const string RootPath = "Assets/_Project";
        private const string ConfigDir = RootPath + "/Config";
        private const string MaterialDir = RootPath + "/Materials";
        private const string TextureDir = RootPath + "/Art/Textures";
        private const string MeshDir = RootPath + "/Meshes";
        private const string PrefabDir = RootPath + "/Prefabs";
        private const string CustomHamsterPrefabPath = PrefabDir + "/Hamster_Custom.prefab";
        private const string TitleLogoPath = RootPath + "/Art/Sprites/UI/title_logo.png";
        private const string SceneDir = RootPath + "/Scenes";
        private const string ScenePath = SceneDir + "/M1_PhysicsPrototype.unity";

        private const int LayerCoin = 8;
        private const int LayerPusher = 9;
        private const int LayerStage = 10;
        private const int LayerTrigger = 11;

        [MenuItem("HamsterPusher/Setup M1-M4 Complete Prototype")]
        public static void BuildM1Prototype()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Play Mode Active",
                    "現在 Play（再生）中です。上部の ▶ ボタンで Play を停止してから、もう一度「Setup M1-M4 Complete Prototype」を実行してください。",
                    "OK");
                return;
            }

            EnsureFolders();
            ConfigureLayerCollisionMatrix();

            // 1. Physics Materials (Unity 6 PhysicsMaterial API)
            var pmCoin = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_Coin.physicMaterial", 0.18f, 0.20f, 0.02f);
            var pmPusher = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_Pusher.physicMaterial", 0.52f, 0.58f, 0.0f);
            var pmStage = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_Stage.physicMaterial", 0.34f, 0.40f, 0.02f);
            var pmPegBounce = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_PegBounce.physicMaterial", 0.0f, 0.0f, 0.35f);
            var pmGlassZeroFriction = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_GlassZeroFriction.physicMaterial", 0.0f, 0.0f, 0.05f);
            var pmFieldBall = CreateOrUpdatePhysicsMaterial(MaterialDir + "/PM_FieldBall.physicMaterial", 0.14f, 0.14f, 0.22f);

            // 2. Procedural Textures & URP Materials (Arcade Cabinet Iteration 1)
            CabinetArtFactory.GenerateCoinTextures(
                TextureDir + "/Tex_CoinNormal_Albedo.png",
                TextureDir + "/Tex_CoinNormal_Normal.png",
                new Color(0.95f, 0.76f, 0.18f),
                new Color(1.00f, 0.90f, 0.42f));
            CabinetArtFactory.GenerateCoinTextures(
                TextureDir + "/Tex_CoinHigh_Albedo.png",
                TextureDir + "/Tex_CoinHigh_Normal.png",
                new Color(0.86f, 0.14f, 0.22f),
                new Color(1.00f, 0.92f, 0.42f),
                embossTenDigit: true);
            CabinetArtFactory.GenerateDeckTexture(
                TextureDir + "/Tex_PusherDeck.png",
                new Color(0.11f, 0.20f, 0.36f),
                new Color(0.22f, 0.38f, 0.62f),
                diamondPattern: false);
            CabinetArtFactory.GenerateDeckTexture(
                TextureDir + "/Tex_BaseDeck.png",
                new Color(0.10f, 0.12f, 0.17f),
                new Color(0.18f, 0.22f, 0.29f),
                diamondPattern: true);
            CabinetArtFactory.GenerateBackboardTexture(TextureDir + "/Tex_Backboard.png");
            CabinetArtFactory.GenerateGlowParticleTexture(TextureDir + "/Tex_VfxGlow.png");

            var texCoinNormA = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_CoinNormal_Albedo.png");
            var texCoinNormN = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_CoinNormal_Normal.png");
            var texCoinHighA = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_CoinHigh_Albedo.png");
            var texCoinHighN = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_CoinHigh_Normal.png");
            var texPusherDeck = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_PusherDeck.png");
            var texBaseDeck = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_BaseDeck.png");
            var texBackboard = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_Backboard.png");

            var matCoinNormal = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_CoinNormal.mat", Color.white, 0.88f, 0.76f, texCoinNormA, texCoinNormN);
            var matCoinHigh = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_CoinHighValue.mat", Color.white, 0.85f, 0.78f, texCoinHighA, texCoinHighN);
            var matPusherUpper = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_PusherUpper.mat", new Color(0.85f, 0.95f, 1.0f), 0.55f, 0.62f, texPusherDeck);
            var matPusherLower = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_PusherLower.mat", new Color(0.65f, 0.78f, 0.96f), 0.55f, 0.58f, texPusherDeck);
            var matStage = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Stage.mat", Color.white, 0.35f, 0.48f, texBaseDeck);
            var matWall = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Wall.mat", new Color(0.13f, 0.15f, 0.21f), 0.45f, 0.50f);
            var matBackboard = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Backboard.mat", Color.white, 0.25f, 0.45f, texBackboard);
            var matChrome = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Chrome.mat", new Color(0.84f, 0.88f, 0.94f), 0.92f, 0.86f);
            var matBrassTrim = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_BrassTrim.mat", new Color(0.96f, 0.76f, 0.24f), 0.88f, 0.78f);
            var matChucker = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Chucker.mat", new Color(0.15f, 0.92f, 0.98f), 0.2f, 0.7f, emissionColor: new Color(0.10f, 0.80f, 0.95f) * 1.6f);
            var matLedWarm = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_LedWarm.mat", new Color(1.0f, 0.92f, 0.58f), 0.1f, 0.8f, emissionColor: new Color(1.0f, 0.82f, 0.32f) * 2.4f);
            var matLedCyan = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_LedCyan.mat", new Color(0.30f, 0.95f, 1.0f), 0.1f, 0.8f, emissionColor: new Color(0.15f, 0.85f, 1.0f) * 2.0f);
            var matLedAmber = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_LedAmber.mat", new Color(1.0f, 0.65f, 0.15f), 0.1f, 0.8f, emissionColor: new Color(1.0f, 0.55f, 0.10f) * 2.0f);
            var matHamsterStage = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_HamsterStage.mat", new Color(0.45f, 0.12f, 0.18f), 0.25f, 0.55f);
            var matNozzle = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_Nozzle.mat", new Color(0.90f, 0.24f, 0.22f), 0.60f, 0.72f);
            var matHamsterFur = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_HamsterFur.mat", new Color(0.92f, 0.72f, 0.45f), 0.05f, 0.25f);
            var matHamsterBelly = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_HamsterBelly.mat", new Color(0.98f, 0.95f, 0.88f), 0.0f, 0.2f);
            var matHamsterDark = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_HamsterDark.mat", new Color(0.08f, 0.08f, 0.10f), 0.3f, 0.7f);
            var matHamsterPink = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_HamsterPink.mat", new Color(0.96f, 0.58f, 0.65f), 0.0f, 0.3f);
            var matGold = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_HamsterGold.mat", new Color(1.0f, 0.84f, 0.15f), 0.92f, 0.85f);
            var matMirrorBall = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_MirrorBall.mat", new Color(0.85f, 0.95f, 1.0f), 0.95f, 0.95f, emissionColor: new Color(0.75f, 0.90f, 1.0f) * 1.4f);
            var matFieldBall = CreateOrUpdateUrpMaterial(MaterialDir + "/Mat_FieldBall.mat", new Color(0.22f, 0.96f, 0.78f), 0.85f, 0.94f, emissionColor: new Color(0.20f, 0.98f, 0.76f) * 1.95f);
            var texVfxGlow = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureDir + "/Tex_VfxGlow.png");
            var matVfxParticle = CreateOrUpdateParticleMaterial(MaterialDir + "/Mat_VfxParticle.mat", texVfxGlow);

            // 3. Config ScriptableObjects (sync slim 2-tier moving pusher defaults)
            var pusherConfig = LoadOrCreateAsset<PusherConfig>(ConfigDir + "/PusherConfig.asset");
            pusherConfig.upperStrokeLength = 1.0f;
            pusherConfig.upperCycleDuration = 2.6f;
            pusherConfig.enableLowerPusherMotion = true;
            pusherConfig.lowerStrokeLength = 1.1f;
            pusherConfig.lowerPhaseOffset = 0.5f;
            EditorUtility.SetDirty(pusherConfig);

            var coinConfig = LoadOrCreateAsset<CoinPhysicsConfig>(ConfigDir + "/CoinPhysicsConfig.asset");
            coinConfig.launchVelocity = new Vector3(0f, -1.6f, 0f);
            coinConfig.initialNormalPoolSize = 420;
            coinConfig.normalCoinThreshold = 320;
            EditorUtility.SetDirty(coinConfig);

            var danceConfig = LoadOrCreateAsset<DanceLotteryConfig>(ConfigDir + "/DanceLotteryConfig.asset");
            EditorUtility.SetDirty(danceConfig);

            var jpcConfig = LoadOrCreateAsset<JpcRushConfig>(ConfigDir + "/JpcRushConfig.asset");
            EditorUtility.SetDirty(jpcConfig);

            var gimmickConfig = LoadOrCreateAsset<FieldGimmickConfig>(ConfigDir + "/FieldGimmickConfig.asset");
            EditorUtility.SetDirty(gimmickConfig);

            var postProcessProfile = CreateOrUpdatePostProcessProfile(ConfigDir + "/ArcadePostProcessProfile.asset");

            // 4. Procedural Coin Meshes (2/3 size: radius 0.186, height 0.060 for dense arcade feel) & Prefabs
            var coinColliderMesh = CreateOrUpdateCoinMesh(MeshDir + "/CoinMesh_16Seg.asset", radius: 0.186f, height: 0.060f, segments: 16);
            var coinVisualMesh = CabinetArtFactory.CreateOrUpdateRimmedCoinMesh(MeshDir + "/CoinMesh_Rim24Seg.asset", radius: 0.186f, height: 0.060f, segments: 24);
            var normalCoinPrefab = CreateCoinPrefab(PrefabDir + "/Coin_Normal.prefab", coinVisualMesh, coinColliderMesh, matCoinNormal, pmCoin, 1, false, 1.0f);
            var highCoinPrefab = CreateCoinPrefab(PrefabDir + "/Coin_HighValue.prefab", coinVisualMesh, coinColliderMesh, matCoinHigh, pmCoin, 10, true, 1.12f);
            var fieldBallPrefab = CreateFieldBallPrefab(PrefabDir + "/FieldBall_Orb.prefab", matFieldBall, pmFieldBall);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 5. Build M1_PhysicsPrototype Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (Landscape framing + URP Post-Processing Bloom/ACES + FXAA)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.09f);
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 100f;
            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            urpCamData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 5.8f, -8.8f);
            camGo.transform.rotation = Quaternion.Euler(26f, 0f, 0f);

            // Arcade Ambient & Lighting (Dark arcade room + warm overhead key + stage accent + ReflectionProbe)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.14f, 0.18f, 0.30f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.16f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.06f, 0.09f);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.05f;
            light.color = new Color(1f, 0.96f, 0.90f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -28f, 0f);

            // Global URP Volume (Bloom + ACES Tonemapping + subtle Vignette)
            var volumeGo = new GameObject("Global PostProcess Volume");
            var globalVolume = volumeGo.AddComponent<Volume>();
            globalVolume.isGlobal = true;
            globalVolume.priority = 1f;

            // Core Managers
            var managersRoot = new GameObject("--- Managers ---");
            var sessionState = managersRoot.AddComponent<GameSessionState>();
            var coinPool = managersRoot.AddComponent<CoinPool>();
            var densityOptimizer = managersRoot.AddComponent<CoinDensityOptimizer>();
            var audioManager = managersRoot.AddComponent<ProceduralAudioManager>();
            var visualSettingsManager = managersRoot.AddComponent<VisualSettingsManager>();
            var saveDataManager = managersRoot.AddComponent<SaveDataManager>();
            var recoveryManager = managersRoot.AddComponent<CoinRecoveryManager>();
            var lotteryController = managersRoot.AddComponent<DanceLotteryController>();
            var jpcRushController = managersRoot.AddComponent<JpcRushController>();
            var cabinetLightController = managersRoot.AddComponent<CabinetLightController>();
            var vfxManager = managersRoot.AddComponent<ArcadeVfxManager>();
            var gimmickManager = managersRoot.AddComponent<FieldGimmickManager>();
            var cageShopManager = managersRoot.AddComponent<CageShopManager>();
            var titleScreenController = managersRoot.AddComponent<TitleScreenController>();
            var juiceManager = managersRoot.AddComponent<GameplayJuiceManager>();
            var missionManager = managersRoot.AddComponent<MissionManager>();
            var danceGalleryManager = managersRoot.AddComponent<DanceGalleryManager>();
            var debugHud = managersRoot.AddComponent<PrototypeDebugHud>();

            var coinContainer = new GameObject("CoinPoolContainer");
            var ballContainer = new GameObject("FieldBallContainer");

            // 2-Tier Pusher Machine Root
            var machineRoot = new GameObject("PusherMachine_2Tier");
            var pusherController = machineRoot.AddComponent<TwoTierPusherController>();

            // Base Static Table (Front drop edge at z = -2.5, width 4.1 so lateral pressure spills coins under side covers)
            var baseTable = CreateBox("LowerTable_Base", machineRoot.transform,
                new Vector3(0f, -0.25f, 0.05f), new Vector3(4.1f, 0.5f, 5.1f),
                matStage, pmStage, LayerStage);
            // Realistic arcade front uphill lip slope (+6.5 deg toward -Z) so coins build up tension and spill laterally into side-out loss
            var frontSlope = CreateBox("FrontEdge_UphillSlope", machineRoot.transform,
                new Vector3(0f, -0.015f, -2.20f), new Vector3(4.1f, 0.12f, 0.68f),
                matChrome, pmStage, LayerStage);
            frontSlope.transform.localRotation = Quaternion.Euler(6.5f, 0f, 0f);

            // Front medal tray skirt (leaves central drop gap visible for chuckers)
            CreateVisualBox("FrontTray_Back", machineRoot.transform, new Vector3(0f, -0.95f, -2.54f), new Vector3(4.4f, 0.55f, 0.10f), matWall);
            CreateVisualBox("FrontTray_Lip", machineRoot.transform, new Vector3(0f, -1.15f, -3.25f), new Vector3(4.8f, 0.16f, 0.14f), matChrome);

            // 2nd Tier Moving Pusher (Slim: height 0.34, y = 0.0..0.34, front moves z = -0.3 -> -1.4)
            var lowerPusher = CreateBox("LowerPusher_Moving", machineRoot.transform,
                new Vector3(0f, 0.17f, 2.20f), new Vector3(4.05f, 0.34f, 5.0f),
                matPusherLower, pmPusher, LayerPusher, addKinematicRb: true);
            DecoratePusherTier(lowerPusher.transform, matBrassTrim, matChrome, matLedAmber);

            // 1st Tier Moving Pusher (Slim: height 0.34, y = 0.34..0.68, front moves z = +1.8 -> +0.8)
            var upperPusher = CreateBox("UpperPusher_Moving", machineRoot.transform,
                new Vector3(0f, 0.51f, 3.80f), new Vector3(4.05f, 0.34f, 4.0f),
                matPusherUpper, pmPusher, LayerPusher, addKinematicRb: true);
            DecoratePusherTier(upperPusher.transform, matBrassTrim, matChrome, matLedCyan);

            // Backboard (Decorative arcade backboard + 3-row bouncy brass pegs + invisible front glass guide so coins truly bounce!)
            CreateBox("Backboard", machineRoot.transform,
                new Vector3(0f, 1.62f, 2.75f), new Vector3(4.8f, 1.86f, 0.3f),
                matBackboard, pmStage, LayerStage);
            CreateVisualBox("Backboard_TopTrim", machineRoot.transform, new Vector3(0f, 2.58f, 2.66f), new Vector3(4.95f, 0.12f, 0.36f), matBrassTrim);
            BuildBackboardPegs(machineRoot.transform, matBrassTrim, pmPegBounce, pmGlassZeroFriction);

            // Royal Arch Live Stage for Hamunigiri (returns marquee LED renderers for CabinetLightController)
            var marqueeLedList = new List<MeshRenderer>(16);
            var sideLedList = new List<MeshRenderer>(16);
            var sideCoverRendererList = new List<MeshRenderer>(4);
            var hamsterStage = BuildArcadeLiveStage(
                machineRoot.transform,
                matHamsterStage, matBrassTrim, matChrome, matLedWarm, pmStage, marqueeLedList);

            // Cage Shop Decor Anchors (on top of the left & right arcade side decks so purchased items stay clearly visible)
            var leftDecorAnchor = new GameObject("CageDecorAnchor_Left");
            leftDecorAnchor.transform.SetParent(machineRoot.transform);
            leftDecorAnchor.transform.position = new Vector3(-2.58f, 0.51f, -0.55f);

            var rightDecorAnchor = new GameObject("CageDecorAnchor_Right");
            rightDecorAnchor.transform.SetParent(machineRoot.transform);
            rightDecorAnchor.transform.position = new Vector3(2.58f, 0.51f, -0.55f);

            // Cabinet Accent Point Lights (warm field gleam + hamster stage spotlight) + OnAwake ReflectionProbe for metallic coins
            CreateCabinetAccentLight("FieldWarmLight", machineRoot.transform, new Vector3(0f, 3.2f, -0.4f), new Color(1.0f, 0.92f, 0.76f), intensity: 4.5f, range: 9.0f);
            CreateCabinetAccentLight("StageSpotLight", machineRoot.transform, new Vector3(0f, 4.4f, 1.9f), new Color(1.0f, 0.96f, 0.88f), intensity: 3.8f, range: 7.5f);
            var cabinetReflectionProbe = CreateCabinetReflectionProbe(machineRoot.transform, new Vector3(0f, 2.0f, 0.4f));

            // Hamster Actor on top of the rear dance stage:
            // Prefer user's custom 3D/2D Prefab (Hamster_Custom.prefab) if present; otherwise build placeholder.
            HamsterActorBase hamsterActor = TryInstantiateCustomHamster(machineRoot.transform, new Vector3(0f, 2.83f, 3.20f));
            bool usingCustomHamster = hamsterActor != null;
            if (!usingCustomHamster)
            {
                hamsterActor = BuildPlaceholderHamster(
                    machineRoot.transform,
                    new Vector3(0f, 2.83f, 3.20f),
                    matHamsterFur, matHamsterBelly, matHamsterDark, matHamsterPink, matGold, matMirrorBall);
            }

            // JPC Disco Point Lights (activated during Harvest Rush)
            var discoLightL = CreateDiscoLight("JpcDiscoLight_L", machineRoot.transform, new Vector3(-1.4f, 4.4f, 2.7f), new Color(1f, 0.3f, 0.8f));
            var discoLightR = CreateDiscoLight("JpcDiscoLight_R", machineRoot.transform, new Vector3(1.4f, 4.4f, 2.7f), new Color(0.2f, 0.9f, 1f));

            // Stepped Arcade Side Cabinets + Covered Side-Out Loss Slits (no exposed holes, no blocking pins)
            BuildArcadeSideWall(machineRoot.transform, isLeft: true, matWall, matBrassTrim, matLedWarm, pmStage, sideLedList, sideCoverRendererList);
            BuildArcadeSideWall(machineRoot.transform, isLeft: false, matWall, matBrassTrim, matLedWarm, pmStage, sideLedList, sideCoverRendererList);

            // Twin Arcade LED Chucker Gates (Physical walls + inner-only trigger so only coins falling INSIDE the pocket count)
            var chuckerGateL = CreateDropChucker(
                "ChuckerGate_LeftDrop", machineRoot.transform,
                new Vector3(-0.98f, -0.52f, -2.78f), gateId: 1,
                matBrassTrim, matChucker, pmStage, sessionState, audioManager);
            var chuckerGateR = CreateDropChucker(
                "ChuckerGate_RightDrop", machineRoot.transform,
                new Vector3(0.98f, -0.52f, -2.78f), gateId: 2,
                matBrassTrim, matChucker, pmStage, sessionState, audioManager);

            // Coin Collector Zones
            // PlayerWin width = 3.9 (strictly inside front edge so side-dropped coins never count as Win)
            var winZone = CreateTriggerZone("Collector_PlayerWin", machineRoot.transform,
                new Vector3(0f, -1.45f, -3.25f), new Vector3(3.9f, 0.8f, 1.8f),
                CoinCollectorZone.CollectorZoneType.PlayerWin, coinPool, sessionState, audioManager);

            // SideOut zones hidden right under the left/right side covers (|x| > 2.05) to quietly collect loss coins
            var sideOutL = CreateTriggerZone("Collector_SideOut_Left", machineRoot.transform,
                new Vector3(-2.75f, -0.65f, -1.25f), new Vector3(1.35f, 1.8f, 3.2f),
                CoinCollectorZone.CollectorZoneType.SideOut, coinPool, sessionState, null);

            var sideOutR = CreateTriggerZone("Collector_SideOut_Right", machineRoot.transform,
                new Vector3(2.75f, -0.65f, -1.25f), new Vector3(1.35f, 1.8f, 3.2f),
                CoinCollectorZone.CollectorZoneType.SideOut, coinPool, sessionState, null);

            var safetyFloor = CreateTriggerZone("Collector_SafetyFloor", machineRoot.transform,
                new Vector3(0f, -4.0f, 0f), new Vector3(20f, 0.8f, 20f),
                CoinCollectorZone.CollectorZoneType.SideOut, coinPool, sessionState, null);

            // Coin Launcher (Centered in the wider z = 2.14..2.60 peg channel so coins never jam)
            CreateVisualBox("LauncherSlideRail", machineRoot.transform, new Vector3(0f, 2.66f, 2.38f), new Vector3(4.2f, 0.08f, 0.10f), matChrome);
            var launcherGo = new GameObject("CoinLauncher");
            launcherGo.transform.SetParent(machineRoot.transform);
            launcherGo.transform.position = new Vector3(0f, 2.48f, 2.37f);
            var nozzleVisual = BuildArcadeLauncherNozzle(launcherGo.transform, matChrome, matBrassTrim, matNozzle);
            var coinLauncher = launcherGo.AddComponent<CoinLauncher>();

            // Coin Payout Shooter (Top chute for win payouts)
            var payoutGo = new GameObject("CoinPayoutShooter");
            payoutGo.transform.SetParent(machineRoot.transform);
            payoutGo.transform.position = new Vector3(0f, 2.75f, 2.30f);
            var payoutShooter = payoutGo.AddComponent<CoinPayoutShooter>();

            // 6. Load saved assets AFTER NewScene (NewScene unloads unreferenced assets in Unity 6) and wire references
            pusherConfig = AssetDatabase.LoadAssetAtPath<PusherConfig>(ConfigDir + "/PusherConfig.asset");
            coinConfig = AssetDatabase.LoadAssetAtPath<CoinPhysicsConfig>(ConfigDir + "/CoinPhysicsConfig.asset");
            danceConfig = AssetDatabase.LoadAssetAtPath<DanceLotteryConfig>(ConfigDir + "/DanceLotteryConfig.asset");
            jpcConfig = AssetDatabase.LoadAssetAtPath<JpcRushConfig>(ConfigDir + "/JpcRushConfig.asset");
            gimmickConfig = AssetDatabase.LoadAssetAtPath<FieldGimmickConfig>(ConfigDir + "/FieldGimmickConfig.asset");
            postProcessProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ConfigDir + "/ArcadePostProcessProfile.asset");
            matVfxParticle = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/Mat_VfxParticle.mat");
            globalVolume.sharedProfile = postProcessProfile;
            EditorUtility.SetDirty(globalVolume);

            // Build Iteration 3 Particle VFX (chucker spark, win coin sparkle, JPC confetti shower, stage burst)
            BuildArcadeVfxSystems(machineRoot.transform, vfxManager, matVfxParticle);
            var normalCoinGo = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Coin_Normal.prefab");
            var highCoinGo = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Coin_HighValue.prefab");
            var fieldBallGo = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/FieldBall_Orb.prefab");
            normalCoinPrefab = normalCoinGo != null ? normalCoinGo.GetComponent<CoinEntity>() : null;
            highCoinPrefab = highCoinGo != null ? highCoinGo.GetComponent<CoinEntity>() : null;
            fieldBallPrefab = fieldBallGo != null ? fieldBallGo.GetComponent<FieldBallEntity>() : null;

            if (!usingCustomHamster)
            {
                matHamsterFur = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/Mat_HamsterFur.mat");
                matGold = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/Mat_HamsterGold.mat");
                SetField(hamsterActor, "normalBodyMaterial", matHamsterFur);
                SetField(hamsterActor, "goldBodyMaterial", matGold);
            }

            SetField(coinPool, "config", coinConfig);
            SetField(coinPool, "normalCoinPrefab", normalCoinPrefab);
            SetField(coinPool, "highValueCoinPrefab", highCoinPrefab);
            SetField(coinPool, "poolContainer", coinContainer.transform);

            SetField(pusherController, "config", pusherConfig);
            SetField(pusherController, "upperPusherBody", upperPusher.GetComponent<Rigidbody>());
            SetField(pusherController, "lowerPusherBody", lowerPusher.GetComponent<Rigidbody>());

            SetField(coinLauncher, "config", coinConfig);
            SetField(coinLauncher, "coinPool", coinPool);
            SetField(coinLauncher, "sessionState", sessionState);
            SetField(coinLauncher, "audioManager", audioManager);
            SetField(coinLauncher, "nozzleVisual", nozzleVisual.transform);
            SetField(coinLauncher, "mainCamera", cam);

            SetField(payoutShooter, "config", coinConfig);
            SetField(payoutShooter, "coinPool", coinPool);
            SetField(payoutShooter, "chuteOrigin", payoutGo.transform);

            SetField(densityOptimizer, "config", coinConfig);
            SetField(densityOptimizer, "coinPool", coinPool);

            SetField(saveDataManager, "sessionState", sessionState);
            SetField(saveDataManager, "audioManager", audioManager);
            SetField(saveDataManager, "visualSettingsManager", visualSettingsManager);
            SetField(saveDataManager, "cageShopManager", cageShopManager);

            SetField(cageShopManager, "sessionState", sessionState);
            SetField(cageShopManager, "saveDataManager", saveDataManager);
            SetField(cageShopManager, "audioManager", audioManager);
            SetField(cageShopManager, "vfxManager", vfxManager);
            SetField(cageShopManager, "leftDecorAnchor", leftDecorAnchor.transform);
            SetField(cageShopManager, "rightDecorAnchor", rightDecorAnchor.transform);
            SetField(cageShopManager, "stagePlatformRenderer", hamsterStage.GetComponent<MeshRenderer>());
            SetObjectArrayField(cageShopManager, "sideCoverRenderers", sideCoverRendererList.ToArray());

            matCoinNormal = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/Mat_CoinNormal.mat");
            matCoinHigh = AssetDatabase.LoadAssetAtPath<Material>(MaterialDir + "/Mat_CoinHighValue.mat");
            SetField(visualSettingsManager, "normalCoinMaterial", matCoinNormal);
            SetField(visualSettingsManager, "highValueCoinMaterial", matCoinHigh);
            SetField(visualSettingsManager, "cabinetReflectionProbe", cabinetReflectionProbe);

            SetField(recoveryManager, "sessionState", sessionState);
            SetField(recoveryManager, "saveDataManager", saveDataManager);

            SetField(chuckerGateL, "lotteryConfig", danceConfig);
            SetField(chuckerGateL, "vfxManager", vfxManager);
            SetField(chuckerGateR, "lotteryConfig", danceConfig);
            SetField(chuckerGateR, "vfxManager", vfxManager);
            SetField(winZone, "vfxManager", vfxManager);
            SetField(winZone, "gimmickManager", gimmickManager);
            SetField(sideOutL, "gimmickManager", gimmickManager);
            SetField(sideOutR, "gimmickManager", gimmickManager);
            SetField(safetyFloor, "gimmickManager", gimmickManager);

            SetField(gimmickManager, "config", gimmickConfig);
            SetField(gimmickManager, "ballPrefab", fieldBallPrefab);
            SetField(gimmickManager, "ballContainer", ballContainer.transform);
            SetField(gimmickManager, "coinPool", coinPool);
            SetField(gimmickManager, "sessionState", sessionState);
            SetField(gimmickManager, "lotteryController", lotteryController);
            SetField(gimmickManager, "jpcRushController", jpcRushController);
            SetField(gimmickManager, "audioManager", audioManager);
            SetField(gimmickManager, "vfxManager", vfxManager);

            SetField(lotteryController, "config", danceConfig);
            SetField(lotteryController, "sessionState", sessionState);
            SetField(lotteryController, "payoutShooter", payoutShooter);
            SetField(lotteryController, "hamsterActor", hamsterActor);
            SetField(lotteryController, "jpcRushController", jpcRushController);
            SetField(lotteryController, "audioManager", audioManager);
            SetField(lotteryController, "vfxManager", vfxManager);
            SetField(lotteryController, "gimmickManager", gimmickManager);

            SetField(jpcRushController, "config", jpcConfig);
            SetField(jpcRushController, "sessionState", sessionState);
            SetField(jpcRushController, "payoutShooter", payoutShooter);
            SetField(jpcRushController, "hamsterActor", hamsterActor);
            SetField(jpcRushController, "mainCamera", cam);
            SetField(jpcRushController, "mainDirectionalLight", light);
            SetObjectArrayField(jpcRushController, "jpcDiscoLights", new Object[] { discoLightL, discoLightR });
            SetField(jpcRushController, "audioManager", audioManager);
            SetField(jpcRushController, "vfxManager", vfxManager);

            SetField(cabinetLightController, "lotteryController", lotteryController);
            SetField(cabinetLightController, "jpcRushController", jpcRushController);
            SetObjectArrayField(cabinetLightController, "marqueeLedRenderers", marqueeLedList.ToArray());
            SetObjectArrayField(cabinetLightController, "sideLedRenderers", sideLedList.ToArray());

            SetField(sessionState, "maxLotteryStock", 5);
            SetField(debugHud, "sessionState", sessionState);
            SetField(debugHud, "coinPool", coinPool);
            SetField(debugHud, "payoutShooter", payoutShooter);
            SetField(debugHud, "densityOptimizer", densityOptimizer);
            SetField(debugHud, "lotteryController", lotteryController);
            SetField(debugHud, "jpcRushController", jpcRushController);
            SetField(debugHud, "saveDataManager", saveDataManager);
            SetField(debugHud, "recoveryManager", recoveryManager);
            SetField(debugHud, "audioManager", audioManager);
            SetField(debugHud, "visualSettingsManager", visualSettingsManager);
            SetField(debugHud, "gimmickManager", gimmickManager);
            SetField(debugHud, "cageShopManager", cageShopManager);
            SetField(debugHud, "titleScreenController", titleScreenController);
            SetField(debugHud, "missionManager", missionManager);
            SetField(debugHud, "juiceManager", juiceManager);

            SetField(juiceManager, "targetCamera", cam);

            SetField(missionManager, "sessionState", sessionState);
            SetField(missionManager, "saveDataManager", saveDataManager);
            SetField(missionManager, "audioManager", audioManager);

            SetField(danceGalleryManager, "lotteryController", lotteryController);
            SetField(danceGalleryManager, "saveDataManager", saveDataManager);

            SetField(saveDataManager, "missionManager", missionManager);
            SetField(saveDataManager, "danceGalleryManager", danceGalleryManager);

            var titleLogoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TitleLogoPath);
            var leftHamsterTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RootPath + "/Art/Sprites/Hamster/hamster_dance.png");
            var rightHamsterTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RootPath + "/Art/Sprites/Hamster/hamster_jpc.png");
            SetField(titleScreenController, "sessionState", sessionState);
            SetField(titleScreenController, "audioManager", audioManager);
            SetField(titleScreenController, "saveDataManager", saveDataManager);
            SetField(titleScreenController, "visualSettingsManager", visualSettingsManager);
            SetField(titleScreenController, "danceGalleryManager", danceGalleryManager);
            SetField(titleScreenController, "jpcRushController", jpcRushController);
            SetField(titleScreenController, "mainCamera", cam);
            if (titleLogoTex != null)
            {
                SetField(titleScreenController, "titleLogoTexture", titleLogoTex);
            }
            if (leftHamsterTex != null)
            {
                SetField(titleScreenController, "leftHamsterTexture", leftHamsterTex);
            }
            if (rightHamsterTex != null)
            {
                SetField(titleScreenController, "rightHamsterTexture", rightHamsterTex);
            }

            // Unused variable suppression
            _ = hamsterStage;
            _ = winZone;

            // Ensure cute Android App Icon is generated & registered
            AndroidBuildHelper.EnsureAndroidAppIcon();

            // Save Scene & Register in Build Settings
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[HamsterPusher] M1-M4 Complete Prototype scene and assets created successfully at: " + ScenePath);
            string actorInfo = usingCustomHamster
                ? "カスタムハムスター Prefab (Hamster_Custom.prefab) を配置しました。"
                : "仮ハムスターを配置しました（Assets/_Project/Prefabs/Hamster_Custom.prefab を置くと自動差し替えされます）。";
            EditorUtility.DisplayDialog(
                "M1-M4 Complete Prototype Setup",
                "M1〜M4 全機能（2段プッシャー・ダンス抽選・収穫ラッシュ・セーブ・回復導線・SE・スッキリHUD）の生成が完了しました！\n" + actorInfo,
                "OK"
            );
        }

        private static HamsterActorBase TryInstantiateCustomHamster(Transform parent, Vector3 basePos)
        {
            var customPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CustomHamsterPrefabPath);
            if (customPrefab == null) return null;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(customPrefab, parent);
            if (instance == null) return null;

            instance.transform.position = basePos;
            var actor = instance.GetComponentInChildren<HamsterActorBase>();
            if (actor == null)
            {
                Debug.LogWarning($"[HamsterPusher] {CustomHamsterPrefabPath} に HamsterActorBase 実装コンポーネントが見つからないため、仮ハムスターへフォールバックします。");
                Object.DestroyImmediate(instance);
                return null;
            }

            Debug.Log($"[HamsterPusher] Using custom hamster prefab: {CustomHamsterPrefabPath}");
            return actor;
        }

        private static Light CreateDiscoLight(string name, Transform parent, Vector3 pos, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 10f;
            l.intensity = 6f;
            l.color = color;
            l.enabled = false;
            return l;
        }

        private static PlaceholderHamsterActor BuildPlaceholderHamster(
            Transform parent, Vector3 basePos,
            Material matFur, Material matBelly, Material matDark, Material matPink, Material matGold, Material matMirror)
        {
            var root = new GameObject("HamsterActor_Placeholder");
            root.transform.SetParent(parent);
            root.transform.position = basePos;

            var bodyRoot = new GameObject("BodyRoot");
            bodyRoot.transform.SetParent(root.transform);
            bodyRoot.transform.localPosition = new Vector3(0f, 0.55f, 0f);

            // Torso & head (cute chubby hamster silhouette)
            var torso = CreateVisualSphere("Torso", bodyRoot.transform, Vector3.zero, new Vector3(0.92f, 1.05f, 0.85f), matFur);
            CreateVisualSphere("Belly", bodyRoot.transform, new Vector3(0f, -0.05f, -0.26f), new Vector3(0.62f, 0.72f, 0.52f), matBelly);

            // Ears
            var earL = CreateVisualSphere("Ear_L", bodyRoot.transform, new Vector3(-0.34f, 0.48f, -0.04f), new Vector3(0.24f, 0.24f, 0.16f), matFur);
            var earR = CreateVisualSphere("Ear_R", bodyRoot.transform, new Vector3(0.34f, 0.48f, -0.04f), new Vector3(0.24f, 0.24f, 0.16f), matFur);

            // Face (eyes, nose, chubby cheeks)
            CreateVisualSphere("Eye_L", bodyRoot.transform, new Vector3(-0.18f, 0.22f, -0.39f), new Vector3(0.11f, 0.11f, 0.08f), matDark);
            CreateVisualSphere("Eye_R", bodyRoot.transform, new Vector3(0.18f, 0.22f, -0.39f), new Vector3(0.11f, 0.11f, 0.08f), matDark);
            CreateVisualSphere("Nose", bodyRoot.transform, new Vector3(0f, 0.12f, -0.43f), new Vector3(0.09f, 0.07f, 0.07f), matPink);
            var cheekL = CreateVisualSphere("Cheek_L", bodyRoot.transform, new Vector3(-0.34f, 0.08f, -0.30f), new Vector3(0.26f, 0.22f, 0.22f), matFur);
            var cheekR = CreateVisualSphere("Cheek_R", bodyRoot.transform, new Vector3(0.34f, 0.08f, -0.30f), new Vector3(0.26f, 0.22f, 0.22f), matFur);

            // Arms
            var armL = CreateVisualSphere("Arm_L", bodyRoot.transform, new Vector3(-0.48f, 0.02f, -0.10f), new Vector3(0.22f, 0.34f, 0.22f), matFur);
            var armR = CreateVisualSphere("Arm_R", bodyRoot.transform, new Vector3(0.48f, 0.02f, -0.10f), new Vector3(0.22f, 0.34f, 0.22f), matFur);

            // Costume 1: Sunglasses
            var sunglasses = new GameObject("Costume_Sunglasses");
            sunglasses.transform.SetParent(bodyRoot.transform);
            sunglasses.transform.localPosition = new Vector3(0f, 0.22f, -0.45f);
            CreateVisualBox("Lens_L", sunglasses.transform, new Vector3(-0.19f, 0f, 0f), new Vector3(0.26f, 0.14f, 0.06f), matDark);
            CreateVisualBox("Lens_R", sunglasses.transform, new Vector3(0.19f, 0f, 0f), new Vector3(0.26f, 0.14f, 0.06f), matDark);
            CreateVisualBox("Bridge", sunglasses.transform, Vector3.zero, new Vector3(0.18f, 0.05f, 0.05f), matDark);

            // Costume 2: Gold Crown
            var crown = new GameObject("Costume_Crown");
            crown.transform.SetParent(bodyRoot.transform);
            crown.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            CreateVisualBox("CrownBase", crown.transform, Vector3.zero, new Vector3(0.42f, 0.14f, 0.42f), matGold);
            CreateVisualBox("CrownPeak_C", crown.transform, new Vector3(0f, 0.12f, -0.16f), new Vector3(0.12f, 0.14f, 0.08f), matGold);
            CreateVisualBox("CrownPeak_L", crown.transform, new Vector3(-0.16f, 0.10f, -0.16f), new Vector3(0.10f, 0.12f, 0.08f), matGold);
            CreateVisualBox("CrownPeak_R", crown.transform, new Vector3(0.16f, 0.10f, -0.16f), new Vector3(0.10f, 0.12f, 0.08f), matGold);

            // JPC Effect: Overhead Mirror Ball
            var mirrorBall = CreateVisualSphere("Effect_MirrorBall", root.transform, new Vector3(0f, 2.05f, 0f), Vector3.one * 0.55f, matMirror);

            var actor = root.AddComponent<PlaceholderHamsterActor>();
            SetField(actor, "bodyRoot", bodyRoot.transform);
            SetField(actor, "leftArm", armL.transform);
            SetField(actor, "rightArm", armR.transform);
            SetField(actor, "leftCheek", cheekL.transform);
            SetField(actor, "rightCheek", cheekR.transform);
            SetField(actor, "sunglassesObject", sunglasses);
            SetField(actor, "crownObject", crown);
            SetField(actor, "mirrorBallObject", mirrorBall.transform);

            var bodyRenderers = new[]
            {
                torso.GetComponent<MeshRenderer>(),
                earL.GetComponent<MeshRenderer>(),
                earR.GetComponent<MeshRenderer>(),
                cheekL.GetComponent<MeshRenderer>(),
                cheekR.GetComponent<MeshRenderer>(),
                armL.GetComponent<MeshRenderer>(),
                armR.GetComponent<MeshRenderer>()
            };
            SetObjectArrayField(actor, "bodyRenderers", bodyRenderers);

            return actor;
        }

        private static GameObject CreateVisualSphere(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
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

        private static void DecoratePusherTier(Transform pusherRoot, Material matGold, Material matChrome, Material matLed)
        {
            // Local coordinates are scaled by pusherRoot.localScale (4.3, 0.34, 4.0~5.0)
            CreateVisualBox("FrontTrim_GoldTop", pusherRoot, new Vector3(0f, 0.42f, -0.503f), new Vector3(1.005f, 0.16f, 0.015f), matGold);
            CreateVisualBox("FrontLed_Strip", pusherRoot, new Vector3(0f, 0.02f, -0.504f), new Vector3(0.94f, 0.22f, 0.012f), matLed);
            CreateVisualBox("FrontTrim_ChromeBot", pusherRoot, new Vector3(0f, -0.38f, -0.503f), new Vector3(1.005f, 0.16f, 0.015f), matChrome);
            CreateVisualBox("SideTrim_L", pusherRoot, new Vector3(-0.495f, 0.46f, 0f), new Vector3(0.015f, 0.12f, 1.0f), matGold);
            CreateVisualBox("SideTrim_R", pusherRoot, new Vector3(0.495f, 0.46f, 0f), new Vector3(0.015f, 0.12f, 1.0f), matGold);
        }

        private static void BuildBackboardPegs(Transform parent, Material matBrass, PhysicsMaterial pmPegBounce, PhysicsMaterial pmGlass)
        {
            var pegRoot = new GameObject("Backboard_BrassPegs");
            pegRoot.transform.SetParent(parent);

            // Invisible zero-friction front glass pane at z = 2.12 leaves 0.46 gap (> coin diameter 0.372) so coins NEVER wedge
            var glassGuide = new GameObject("Backboard_FrontGlassGuide");
            glassGuide.transform.SetParent(pegRoot.transform);
            glassGuide.transform.position = new Vector3(0f, 1.78f, 2.12f);
            glassGuide.layer = LayerStage;
            var glassCol = glassGuide.AddComponent<BoxCollider>();
            glassCol.size = new Vector3(4.3f, 1.48f, 0.04f);
            glassCol.sharedMaterial = pmGlass;

            // Three staggered rows of zero-friction bouncy brass pegs spanning z = 2.16..2.60
            float[] row1X = { -1.56f, -0.78f, 0.0f, 0.78f, 1.56f };
            float[] row2X = { -1.17f, -0.39f, 0.39f, 1.17f };
            float[] row3X = { -1.56f, -0.78f, 0.0f, 0.78f, 1.56f };

            foreach (float x in row1X) CreateBrassPeg(pegRoot.transform, new Vector3(x, 1.98f, 2.38f), matBrass, pmPegBounce);
            foreach (float x in row2X) CreateBrassPeg(pegRoot.transform, new Vector3(x, 1.58f, 2.38f), matBrass, pmPegBounce);
            foreach (float x in row3X) CreateBrassPeg(pegRoot.transform, new Vector3(x, 1.18f, 2.38f), matBrass, pmPegBounce);
        }

        private static void CreateBrassPeg(Transform parent, Vector3 pos, Material matBrass, PhysicsMaterial pmPegBounce)
        {
            var peg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            peg.name = "BrassPeg";
            peg.transform.SetParent(parent);
            peg.transform.position = pos;
            peg.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            peg.transform.localScale = new Vector3(0.08f, 0.22f, 0.08f);
            peg.layer = LayerStage;

            var mr = peg.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = matBrass;

            var col = peg.GetComponent<CapsuleCollider>();
            if (col != null) col.sharedMaterial = pmPegBounce;
        }

        private static GameObject BuildArcadeLiveStage(
            Transform parent, Material matStageVelvet, Material matGold, Material matChrome, Material matLedWarm,
            PhysicsMaterial pmStage, List<MeshRenderer> marqueeLedsOut)
        {
            var stageRoot = new GameObject("HamsterLiveStage_Arcade");
            stageRoot.transform.SetParent(parent);

            // Velvet stage platform + gold trim skirt
            var deck = CreateBox("StagePlatform_Main", stageRoot.transform,
                new Vector3(0f, 2.68f, 3.35f), new Vector3(4.0f, 0.28f, 1.65f),
                matStageVelvet, pmStage, LayerStage);
            CreateVisualBox("StageTrim_FrontGold", stageRoot.transform, new Vector3(0f, 2.68f, 2.51f), new Vector3(4.12f, 0.30f, 0.08f), matGold);
            CreateVisualBox("StageTrim_TopLip", stageRoot.transform, new Vector3(0f, 2.83f, 2.53f), new Vector3(4.16f, 0.06f, 0.14f), matChrome);

            // Left & right stage columns (compact height so the full LED marquee arch fits cleanly inside the camera frame)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.98f;
                CreateVisualCylinder($"StageColumn_{(side < 0 ? "L" : "R")}", stageRoot.transform,
                    new Vector3(x, 3.55f, 2.75f), new Vector3(0.22f, 0.78f, 0.22f), matGold);
                CreateVisualBox($"StageColumnCap_{(side < 0 ? "L" : "R")}", stageRoot.transform,
                    new Vector3(x, 4.35f, 2.75f), new Vector3(0.34f, 0.12f, 0.34f), matChrome);
            }

            // Overhead semicircular marquee arch + 11 glowing LED marquee bulbs (visible within frame)
            int archSegments = 10;
            float archRadiusX = 2.00f;
            float archRadiusY = 0.56f;
            Vector3 archCenter = new Vector3(0f, 4.32f, 2.75f);

            for (int i = 0; i <= archSegments; i++)
            {
                float t = i / (float)archSegments;
                float angle = Mathf.Lerp(Mathf.PI, 0f, t);
                Vector3 pos = archCenter + new Vector3(Mathf.Cos(angle) * archRadiusX, Mathf.Sin(angle) * archRadiusY, 0f);

                // Arch frame block
                var seg = CreateVisualBox($"StageArchSeg_{i}", stageRoot.transform, pos, new Vector3(0.46f, 0.18f, 0.24f), matGold);
                float tangentDeg = (t - 0.5f) * -72f;
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, tangentDeg);

                // Glowing LED marquee bulb on front face of arch
                var bulb = CreateVisualSphere($"StageMarqueeLed_{i}", stageRoot.transform, pos + new Vector3(0f, 0f, -0.14f), Vector3.one * 0.14f, matLedWarm);
                marqueeLedsOut?.Add(bulb.GetComponent<MeshRenderer>());
            }

            return deck;
        }

        private static void BuildArcadeSideWall(
            Transform parent, bool isLeft, Material matWall, Material matGold, Material matLedWarm,
            PhysicsMaterial pmStage, List<MeshRenderer> sideLedsOut, List<MeshRenderer> sideCoversOut)
        {
            float sign = isLeft ? -1f : 1f;
            string tag = isLeft ? "Left" : "Right";

            // Rear wall (z = +0.15 .. +2.80) keeps upper/middle pusher coins contained
            CreateBox($"SideWall_{tag}_Rear", parent,
                new Vector3(sign * 2.35f, 1.25f, 1.475f), new Vector3(0.30f, 2.70f, 2.65f),
                matWall, pmStage, LayerStage);
            CreateVisualBox($"SideWall_{tag}_TopGold", parent,
                new Vector3(sign * 2.35f, 2.63f, 1.475f), new Vector3(0.36f, 0.10f, 2.75f), matGold);
            CreateVisualBox($"SideWall_{tag}_InnerNeon", parent,
                new Vector3(sign * 2.18f, 1.55f, 1.45f), new Vector3(0.05f, 0.08f, 2.40f), matLedWarm);

            // Front covered side-deck (LID) over z = -2.55 .. +0.15, elevated at y = 0.34 so y = 0.0..0.30 is an open hidden loss slit!
            var coverMain = CreateVisualBox($"SideCoverLid_{tag}_Main", parent,
                new Vector3(sign * 2.58f, 0.42f, -1.20f), new Vector3(1.12f, 0.18f, 2.75f), matWall);
            sideCoversOut?.Add(coverMain.GetComponent<MeshRenderer>());
            CreateVisualBox($"SideCoverLid_{tag}_InnerGoldTrim", parent,
                new Vector3(sign * 2.04f, 0.44f, -1.20f), new Vector3(0.08f, 0.20f, 2.78f), matGold);
            CreateVisualBox($"SideCoverLid_{tag}_OuterSkirt", parent,
                new Vector3(sign * 3.12f, -0.15f, -1.20f), new Vector3(0.14f, 1.30f, 2.78f), matWall);

            // Physical guard wall above y = 0.35 so coins on the 2nd tier pusher never spill sideways,
            // while keeping y = 0.0 .. 0.35 open as the hidden side-out loss slit on the bottom base table.
            var tier2Guard = CreateBox($"SideGuard_{tag}_Tier2", parent,
                new Vector3(sign * 2.12f, 0.72f, -1.20f), new Vector3(0.16f, 0.74f, 2.78f),
                matWall, pmStage, LayerStage);
            var guardMr = tier2Guard.GetComponent<MeshRenderer>();
            if (guardMr != null) Object.DestroyImmediate(guardMr);
            var guardMf = tier2Guard.GetComponent<MeshFilter>();
            if (guardMf != null) Object.DestroyImmediate(guardMf);

            // Decorative embedded LED lamps along the top of the side cover (arcade cabinet look)
            for (int i = 0; i < 4; i++)
            {
                float z = Mathf.Lerp(-0.15f, -2.25f, i / 3f);
                var lamp = CreateVisualBox($"SideCoverLed_{tag}_{i}", parent,
                    new Vector3(sign * 2.48f, 0.52f, z), new Vector3(0.18f, 0.04f, 0.24f), matLedWarm);
                sideLedsOut?.Add(lamp.GetComponent<MeshRenderer>());
            }
        }

        private static VolumeProfile CreateOrUpdatePostProcessProfile(string path)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.62f);

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
            {
                tonemapping = profile.Add<Tonemapping>(true);
            }
            tonemapping.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<Vignette>(out var vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.35f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void CreateCabinetAccentLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static ReflectionProbe CreateCabinetReflectionProbe(Transform parent, Vector3 pos)
        {
            var go = new GameObject("CabinetReflectionProbe");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.resolution = 128;
            probe.size = new Vector3(12f, 10f, 12f);
            probe.intensity = 1.25f;
            return probe;
        }

        private static Material CreateOrUpdateParticleMaterial(string path, Texture2D glowTex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", glowTex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", glowTex);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildArcadeVfxSystems(Transform parent, ArcadeVfxManager vfxManager, Material particleMat)
        {
            var vfxRoot = new GameObject("ArcadeVFX");
            vfxRoot.transform.SetParent(parent);

            // 1. Chucker Hit Spark (Bright Cyan & Gold stars bursting from chucker pocket)
            var chuckerPs = CreateSimpleParticleSystem("Vfx_ChuckerSpark", vfxRoot.transform, Vector3.zero, particleMat,
                startLifetime: 0.55f, startSpeed: 3.4f, startSize: 0.28f, gravity: 0.55f, maxParticles: 100,
                colorA: new Color(0.25f, 0.98f, 1.0f), colorB: new Color(1.0f, 0.94f, 0.35f), shapeRadius: 0.22f, loopRate: 0f);

            // 2. Win Coin Sparkle (Warm gold upward shimmer at front drop)
            var winPs = CreateSimpleParticleSystem("Vfx_WinSparkle", vfxRoot.transform, Vector3.zero, particleMat,
                startLifetime: 0.65f, startSpeed: 2.2f, startSize: 0.24f, gravity: -0.35f, maxParticles: 80,
                colorA: new Color(1.0f, 0.88f, 0.30f), colorB: new Color(1.0f, 0.98f, 0.78f), shapeRadius: 0.28f, loopRate: 0f);

            // 3. JPC Confetti Shower (Continuous colorful celebration rain over hamster stage)
            var confettiPs = CreateSimpleParticleSystem("Vfx_JpcConfetti", vfxRoot.transform, new Vector3(0f, 5.1f, 2.55f), particleMat,
                startLifetime: 2.4f, startSpeed: 1.0f, startSize: 0.30f, gravity: 0.32f, maxParticles: 200,
                colorA: new Color(1.0f, 0.35f, 0.75f), colorB: new Color(1.0f, 0.95f, 0.28f), shapeRadius: 2.2f, loopRate: 42f);
            var confEm = confettiPs.emission;
            confEm.enabled = false;

            // 4. Stage Celebration Burst (Medium/BigWin/Revival/JP fireworks around hamster)
            var burstPs = CreateSimpleParticleSystem("Vfx_StageBurst", vfxRoot.transform, new Vector3(0f, 3.75f, 2.65f), particleMat,
                startLifetime: 1.15f, startSpeed: 5.2f, startSize: 0.38f, gravity: 0.75f, maxParticles: 220,
                colorA: new Color(1.0f, 0.88f, 0.22f), colorB: new Color(0.35f, 0.96f, 1.0f), shapeRadius: 0.55f, loopRate: 0f);

            SetField(vfxManager, "chuckerSparkPs", chuckerPs);
            SetField(vfxManager, "winSparklePs", winPs);
            SetField(vfxManager, "jpcConfettiPs", confettiPs);
            SetField(vfxManager, "stageBurstPs", burstPs);
        }

        private static ParticleSystem CreateSimpleParticleSystem(
            string name, Transform parent, Vector3 pos, Material mat,
            float startLifetime, float startSpeed, float startSize, float gravity, int maxParticles,
            Color colorA, Color colorB, float shapeRadius, float loopRate)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = loopRate > 0f;
            main.startLifetime = startLifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(startSpeed * 0.65f, startSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.7f, startSize);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.gravityModifier = gravity;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = loopRate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = shapeRadius;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
            }

            return ps;
        }

        private static GameObject BuildArcadeLauncherNozzle(Transform parent, Material matChrome, Material matGold, Material matAccent)
        {
            var root = new GameObject("NozzleVisual");
            root.transform.SetParent(parent);
            root.transform.localPosition = Vector3.zero;

            CreateVisualBox("ShooterCarriage", root.transform, new Vector3(0f, 0.10f, 0.10f), new Vector3(0.54f, 0.22f, 0.36f), matChrome);
            CreateVisualBox("ShooterAccent", root.transform, new Vector3(0f, 0.12f, -0.06f), new Vector3(0.42f, 0.14f, 0.16f), matAccent);
            var barrel = CreateVisualCylinder("ShooterBarrel", root.transform, new Vector3(0f, -0.08f, -0.04f), new Vector3(0.24f, 0.18f, 0.24f), matGold);
            barrel.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            return root;
        }

        private static ChuckerGate CreateDropChucker(
            string name, Transform parent, Vector3 pos, int gateId,
            Material matGold, Material matChuckerLed, PhysicsMaterial pmStage,
            GameSessionState sessionState, ProceduralAudioManager audioManager)
        {
            var chuckerGo = new GameObject(name);
            chuckerGo.transform.SetParent(parent);
            chuckerGo.transform.position = pos;
            chuckerGo.layer = LayerTrigger;

            // Inner-only trigger seated below the rim so coins bouncing off walls never trigger lottery
            var chuckerBox = chuckerGo.AddComponent<BoxCollider>();
            chuckerBox.isTrigger = true;
            chuckerBox.center = new Vector3(0f, -0.08f, 0f);
            chuckerBox.size = new Vector3(0.42f, 0.26f, 0.38f);

            var gate = chuckerGo.AddComponent<ChuckerGate>();
            var feedback = BuildArcadeChuckerVisual(chuckerGo, matGold, matChuckerLed, pmStage);

            var so = new SerializedObject(gate);
            so.FindProperty("gateId").intValue = gateId;
            so.ApplyModifiedPropertiesWithoutUndo();

            SetField(gate, "sessionState", sessionState);
            SetField(gate, "audioManager", audioManager);
            SetField(gate, "visualFeedback", feedback);
            return gate;
        }

        private static ChuckerVisualFeedback BuildArcadeChuckerVisual(GameObject chuckerGo, Material matGold, Material matChuckerLed, PhysicsMaterial pmStage)
        {
            var visualRoot = new GameObject("ChuckerVisualRoot");
            visualRoot.transform.SetParent(chuckerGo.transform);
            visualRoot.transform.localPosition = Vector3.zero;

            // Physical pocket walls (LayerStage BoxColliders) enclosing slightly tighter opening (width 0.52 x depth 0.46)
            var leftBar = CreatePocketWall("ChuckerPocket_L", visualRoot.transform, new Vector3(-0.29f, 0.06f, 0f), new Vector3(0.06f, 0.38f, 0.52f), matChuckerLed, pmStage);
            var rightBar = CreatePocketWall("ChuckerPocket_R", visualRoot.transform, new Vector3(0.29f, 0.06f, 0f), new Vector3(0.06f, 0.38f, 0.52f), matChuckerLed, pmStage);
            var frontBar = CreatePocketWall("ChuckerPocket_FrontLed", visualRoot.transform, new Vector3(0f, 0.06f, -0.26f), new Vector3(0.64f, 0.38f, 0.06f), matChuckerLed, pmStage);
            CreateVisualBox("ChuckerPocket_GoldTrim", visualRoot.transform, new Vector3(0f, 0.27f, -0.26f), new Vector3(0.68f, 0.05f, 0.08f), matGold);

            var feedback = chuckerGo.AddComponent<ChuckerVisualFeedback>();
            SetField(feedback, "animatedRoot", visualRoot.transform);
            SetObjectArrayField(feedback, "emissiveRenderers", new Object[]
            {
                leftBar.GetComponent<MeshRenderer>(),
                rightBar.GetComponent<MeshRenderer>(),
                frontBar.GetComponent<MeshRenderer>()
            });
            return feedback;
        }

        private static GameObject CreatePocketWall(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, PhysicsMaterial pmStage)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.layer = LayerStage;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;

            var col = go.GetComponent<BoxCollider>();
            if (col != null) col.sharedMaterial = pmStage;

            return go;
        }

        private static GameObject CreateVisualCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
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

        private static void SetObjectArrayField(Object target, string fieldName, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null && prop.isArray)
            {
                prop.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
        }

        private static void EnsureFolders()
        {
            string[] dirs = { RootPath, ConfigDir, MaterialDir, TextureDir, MeshDir, PrefabDir, SceneDir };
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

        private static Material CreateOrUpdateUrpMaterial(
            string path, Color baseColor, float metallic, float smoothness,
            Texture2D albedoMap = null, Texture2D normalMap = null, Color? emissionColor = null)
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

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedoMap);
            if (mat.HasProperty("_BumpMap"))
            {
                mat.SetTexture("_BumpMap", normalMap);
                if (normalMap != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.0f);
                }
                else
                {
                    mat.DisableKeyword("_NORMALMAP");
                }
            }

            if (emissionColor.HasValue && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }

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
            string path, Mesh visualMesh, Mesh colliderMesh, Material mat, PhysicsMaterial physMat,
            int value, bool isHighValue, float scaleMultiplier)
        {
            var temp = new GameObject(Path.GetFileNameWithoutExtension(path));
            temp.layer = LayerCoin;
            temp.transform.localScale = Vector3.one * scaleMultiplier;

            var mf = temp.AddComponent<MeshFilter>();
            mf.sharedMesh = visualMesh;

            var mr = temp.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;

            var mc = temp.AddComponent<MeshCollider>();
            mc.sharedMesh = colliderMesh;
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

        private static FieldBallEntity CreateFieldBallPrefab(string path, Material mat, PhysicsMaterial physMat)
        {
            // Diameter 0.48 (larger than side slit height 0.30 so it naturally stays on table & never gets lost on sides)
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            temp.name = Path.GetFileNameWithoutExtension(path);
            temp.layer = LayerCoin;
            temp.transform.localScale = Vector3.one * 0.48f;

            var mr = temp.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            var sc = temp.GetComponent<SphereCollider>();
            if (sc != null) sc.sharedMaterial = physMat;

            var rb = temp.AddComponent<Rigidbody>();
            rb.mass = 3.5f;
            rb.linearDamping = 0.04f;
            rb.angularDamping = 0.12f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            temp.AddComponent<FieldBallEntity>();

            var prefabGo = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefabGo.GetComponent<FieldBallEntity>();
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
            CoinCollectorZone.CollectorZoneType zoneType, CoinPool coinPool, GameSessionState sessionState,
            ProceduralAudioManager audioManager)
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
            if (audioManager != null)
            {
                SetField(zone, "audioManager", audioManager);
            }
            return zone;
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
            if (value == null)
            {
                Debug.LogError($"[HamsterPusher] Value is null when setting '{fieldName}' on {target.GetType().Name}");
            }

            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
            else
            {
                Debug.LogWarning($"[HamsterPusher] Property '{fieldName}' not found on {target.GetType().Name}");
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
