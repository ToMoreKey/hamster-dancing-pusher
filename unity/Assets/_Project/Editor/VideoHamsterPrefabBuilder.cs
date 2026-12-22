#if UNITY_EDITOR
using System.IO;
using HamsterPusher.Lottery;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace HamsterPusher.Editor
{
    public static class VideoHamsterPrefabBuilder
    {
        private const string VideoDir = "Assets/_Project/Art/Videos/Hamster";
        private const string SpriteDir = "Assets/_Project/Art/Sprites/Hamster";
        private const string PrefabPath = "Assets/_Project/Prefabs/Hamster_Custom.prefab";
        private const string BrassMatPath = "Assets/_Project/Materials/Mat_BrassTrim.mat";
        private const string WallMatPath = "Assets/_Project/Materials/Mat_Wall.mat";
        private const string MirrorBallMatPath = "Assets/_Project/Materials/Mat_MirrorBall.mat";
        private const string MonitorScreenMatPath = "Assets/_Project/Materials/Mat_MonitorScreen.mat";

        [MenuItem("HamsterPusher/Create Video Monitor Hamster Prefab")]
        public static void CreateVideoMonitorPrefab()
        {
            if (!Directory.Exists(VideoDir))
            {
                Directory.CreateDirectory(VideoDir);
                AssetDatabase.Refresh();
            }

            VideoClip idleClip = LoadVideo("hamster_idle.mp4");
            VideoClip danceClip = LoadVideo("hamster_dance.mp4");
            VideoClip smallClip = LoadVideo("hamster_small.mp4");
            VideoClip mediumClip = LoadVideo("hamster_medium.mp4");
            VideoClip bigClip = LoadVideo("hamster_big.mp4");
            VideoClip missClip = LoadVideo("hamster_miss.mp4");
            VideoClip jpcClip = LoadVideo("hamster_jpc.mp4");

            Sprite idleSp = LoadSprite("hamster_idle.png");
            Sprite danceSp = LoadSprite("hamster_dance.png");
            Sprite smallSp = LoadSprite("hamster_small.png");
            Sprite mediumSp = LoadSprite("hamster_medium.png");
            Sprite bigSp = LoadSprite("hamster_big.png");
            Sprite missSp = LoadSprite("hamster_miss.png");
            Sprite jpcSp = LoadSprite("hamster_jpc.png");

            var matGold = AssetDatabase.LoadAssetAtPath<Material>(BrassMatPath);
            var matBezel = AssetDatabase.LoadAssetAtPath<Material>(WallMatPath);
            var matMirror = AssetDatabase.LoadAssetAtPath<Material>(MirrorBallMatPath);
            var matScreen = EnsureMonitorScreenMaterial();

            var root = new GameObject("Hamster_Custom");

            // Monitor Assembly (16:9 arcade LCD tilted slightly toward camera for optimal readability)
            var monitorPivot = new GameObject("ArcadeMonitor");
            monitorPivot.transform.SetParent(root.transform);
            monitorPivot.transform.localPosition = new Vector3(0f, 0.96f, -0.15f);
            monitorPivot.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            // Outer Gold Frame & Dark Bezel Backing
            var frame = CreateVisualPrimitive(PrimitiveType.Cube, "MonitorFrame_Gold", monitorPivot.transform,
                new Vector3(0f, 0f, 0.08f), new Vector3(3.32f, 1.94f, 0.14f), matGold);
            CreateVisualPrimitive(PrimitiveType.Cube, "MonitorBezel_Dark", monitorPivot.transform,
                new Vector3(0f, 0f, 0.03f), new Vector3(3.18f, 1.80f, 0.08f), matBezel);

            // 16:9 Video Screen Quad (faces -Z toward player camera)
            var screenQuad = CreateVisualPrimitive(PrimitiveType.Quad, "MonitorScreen_Quad", monitorPivot.transform,
                new Vector3(0f, 0f, -0.02f), new Vector3(3.04f, 1.71f, 1f), matScreen);

            // Fallback 2D Sprite positioned slightly in front of screen when no video clip is assigned
            var fallbackRoot = new GameObject("Fallback2D_Root");
            fallbackRoot.transform.SetParent(monitorPivot.transform, false);
            fallbackRoot.transform.localPosition = new Vector3(0f, -0.02f, -0.08f);
            fallbackRoot.transform.localScale = Vector3.one * 0.85f;
            var fallbackSr = fallbackRoot.AddComponent<SpriteRenderer>();
            fallbackSr.sprite = idleSp != null ? idleSp : danceSp;

            // Overhead Mirror Ball for JPC
            var mirrorBall = CreateVisualPrimitive(PrimitiveType.Sphere, "Effect_MirrorBall", root.transform,
                new Vector3(0f, 2.25f, -0.10f), Vector3.one * 0.48f, matMirror);

            var videoPlayer = root.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

            var actor = root.AddComponent<VideoHamsterActor>();
            var so = new SerializedObject(actor);
            so.FindProperty("videoPlayer").objectReferenceValue = videoPlayer;
            so.FindProperty("screenRenderer").objectReferenceValue = screenQuad.GetComponent<MeshRenderer>();
            so.FindProperty("frameRenderer").objectReferenceValue = frame.GetComponent<MeshRenderer>();
            so.FindProperty("mirrorBallObject").objectReferenceValue = mirrorBall.transform;

            so.FindProperty("idleClip").objectReferenceValue = idleClip;
            so.FindProperty("danceClip").objectReferenceValue = danceClip;
            so.FindProperty("smallWinClip").objectReferenceValue = smallClip;
            so.FindProperty("mediumWinClip").objectReferenceValue = mediumClip;
            so.FindProperty("bigWinClip").objectReferenceValue = bigClip;
            so.FindProperty("missClip").objectReferenceValue = missClip;
            so.FindProperty("jpcClip").objectReferenceValue = jpcClip;

            so.FindProperty("fallbackVisualRoot").objectReferenceValue = fallbackRoot.transform;
            so.FindProperty("fallbackRenderer").objectReferenceValue = fallbackSr;
            so.FindProperty("idleSprite").objectReferenceValue = idleSp;
            so.FindProperty("danceSprite").objectReferenceValue = danceSp;
            so.FindProperty("smallWinSprite").objectReferenceValue = smallSp;
            so.FindProperty("mediumWinSprite").objectReferenceValue = mediumSp;
            so.FindProperty("bigWinSprite").objectReferenceValue = bigSp;
            so.FindProperty("missSprite").objectReferenceValue = missSp;
            so.FindProperty("jpcSprite").objectReferenceValue = jpcSp;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int videoCount = (idleClip != null ? 1 : 0) + (danceClip != null ? 1 : 0) + (smallClip != null ? 1 : 0)
                           + (mediumClip != null ? 1 : 0) + (bigClip != null ? 1 : 0) + (missClip != null ? 1 : 0)
                           + (jpcClip != null ? 1 : 0);

            Debug.Log($"[HamsterPusher] Created Video Monitor Hamster Prefab at {PrefabPath} (linked videos: {videoCount}/7)");
            EditorUtility.DisplayDialog(
                "Video Monitor Hamster Prefab Created",
                $"大型液晶モニター版 Prefab を生成しました:\n{PrefabPath}\n・認識された動画(.mp4): {videoCount}/7\n（動画がないポーズは自動で2Dイラストへフォールバックします）\n\n次に「HamsterPusher > Setup M1-M4 Complete Prototype」を実行するとステージへ反映されます！",
                "OK");
        }

        private static Material EnsureMonitorScreenMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MonitorScreenMatPath);
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default");
            if (mat == null)
            {
                string dir = Path.GetDirectoryName(MonitorScreenMatPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                mat = new Material(unlit);
                mat.name = "Mat_MonitorScreen";
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                else mat.color = Color.white;
                AssetDatabase.CreateAsset(mat, MonitorScreenMatPath);
                AssetDatabase.SaveAssets();
            }
            else if (unlit != null && mat.shader != unlit)
            {
                mat.shader = unlit;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static VideoClip LoadVideo(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<VideoClip>(VideoDir + "/" + fileName);
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/" + fileName);
        }

        private static GameObject CreateVisualPrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;

            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }
    }
}
#endif
