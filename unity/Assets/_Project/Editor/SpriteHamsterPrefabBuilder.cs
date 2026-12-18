#if UNITY_EDITOR
using System.IO;
using HamsterPusher.Lottery;
using UnityEditor;
using UnityEngine;

namespace HamsterPusher.Editor
{
    public static class SpriteHamsterPrefabBuilder
    {
        private const string SpriteDir = "Assets/_Project/Art/Sprites/Hamster";
        private const string PrefabPath = "Assets/_Project/Prefabs/Hamster_Custom.prefab";
        private const string MirrorBallMatPath = "Assets/_Project/Materials/Mat_MirrorBall.mat";

        [MenuItem("HamsterPusher/Create 2D Sprite Hamster Prefab")]
        public static void CreateSpriteHamsterPrefab()
        {
            if (!Directory.Exists(SpriteDir))
            {
                Directory.CreateDirectory(SpriteDir);
                AssetDatabase.Refresh();
            }

            // Configure any PNGs inside SpriteDir as Sprite (2D and UI)
            string[] pngFiles = Directory.GetFiles(SpriteDir, "*.png");
            foreach (string file in pngFiles)
            {
                string assetPath = file.Replace("\\", "/");
                if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                {
                    bool changed = false;
                    if (importer.textureType != TextureImporterType.Sprite)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        changed = true;
                    }
                    if (!importer.alphaIsTransparency)
                    {
                        importer.alphaIsTransparency = true;
                        changed = true;
                    }
                    if (!Mathf.Approximately(importer.spritePixelsPerUnit, 512f))
                    {
                        importer.spritePixelsPerUnit = 512f;
                        changed = true;
                    }
                    if (changed) importer.SaveAndReimport();
                }
            }

            Sprite idle = LoadSprite("hamster_idle.png");
            Sprite dance = LoadSprite("hamster_dance.png");
            Sprite medium = LoadSprite("hamster_medium.png");
            Sprite miss = LoadSprite("hamster_miss.png");
            Sprite jpc = LoadSprite("hamster_jpc.png");

            var root = new GameObject("Hamster_Custom");

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform);
            visualRoot.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            visualRoot.transform.localScale = Vector3.one * 1.15f;

            var sr = visualRoot.AddComponent<SpriteRenderer>();
            sr.sprite = idle != null ? idle : dance;

            // Optional overhead Mirror Ball for JPC
            var mirrorBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mirrorBall.name = "Effect_MirrorBall";
            mirrorBall.transform.SetParent(root.transform);
            mirrorBall.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            mirrorBall.transform.localScale = Vector3.one * 0.50f;
            var col = mirrorBall.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mirrorMat = AssetDatabase.LoadAssetAtPath<Material>(MirrorBallMatPath);
            if (mirrorMat != null) mirrorBall.GetComponent<MeshRenderer>().sharedMaterial = mirrorMat;

            var actor = root.AddComponent<SpriteHamsterActor>();
            var so = new SerializedObject(actor);
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            so.FindProperty("mainRenderer").objectReferenceValue = sr;
            so.FindProperty("idleSprite").objectReferenceValue = idle;
            so.FindProperty("danceSprite").objectReferenceValue = dance;
            so.FindProperty("mediumWinSprite").objectReferenceValue = medium;
            so.FindProperty("missSprite").objectReferenceValue = miss;
            so.FindProperty("jpcPoseSprite").objectReferenceValue = jpc;
            so.FindProperty("mirrorBallObject").objectReferenceValue = mirrorBall.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int foundCount = (idle != null ? 1 : 0) + (dance != null ? 1 : 0) + (medium != null ? 1 : 0) + (miss != null ? 1 : 0) + (jpc != null ? 1 : 0);
            Debug.Log($"[HamsterPusher] Created 2D Sprite Hamster Prefab at {PrefabPath} (linked sprites: {foundCount}/5)");
            EditorUtility.DisplayDialog(
                "2D Sprite Hamster Prefab Created",
                $"2D ハムスター Prefab を生成しました:\n{PrefabPath}\n（自動認識されたPNG: {foundCount}/5）\n\n次に「HamsterPusher > Setup M1-M4 Complete Prototype」を実行するとステージ上のハムスターが自動で差し替わります！",
                "OK");
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/" + fileName);
        }
    }
}
#endif
