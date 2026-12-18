#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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

            // Configure all PNGs inside SpriteDir as Sprite (2D and UI), PPU=512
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

            // Single fallback sprites
            Sprite idle = LoadSprite("hamster_idle.png");
            Sprite dance = LoadSprite("hamster_dance.png");
            Sprite small = LoadSprite("hamster_small.png");
            Sprite medium = LoadSprite("hamster_medium.png");
            Sprite big = LoadSprite("hamster_big.png");
            Sprite miss = LoadSprite("hamster_miss.png");
            Sprite jpc = LoadSprite("hamster_jpc.png");

            // Frame sequence sprites (e.g. hamster_dance_01.png, hamster_dance_02.png, ...)
            Sprite[] idleFrames = LoadSequenceSprites("hamster_idle_");
            Sprite[] danceFrames = LoadSequenceSprites("hamster_dance_");
            Sprite[] smallFrames = LoadSequenceSprites("hamster_small_");
            Sprite[] mediumFrames = LoadSequenceSprites("hamster_medium_");
            Sprite[] bigFrames = LoadSequenceSprites("hamster_big_");
            Sprite[] missFrames = LoadSequenceSprites("hamster_miss_");
            Sprite[] jpcFrames = LoadSequenceSprites("hamster_jpc_");

            var root = new GameObject("Hamster_Custom");

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(root.transform);
            visualRoot.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            visualRoot.transform.localScale = Vector3.one * 1.15f;

            var sr = visualRoot.AddComponent<SpriteRenderer>();
            sr.sprite = idle != null ? idle : (idleFrames.Length > 0 ? idleFrames[0] : dance);

            // Overhead Mirror Ball for JPC
            var mirrorBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mirrorBall.name = "Effect_MirrorBall";
            mirrorBall.transform.SetParent(root.transform);
            mirrorBall.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            mirrorBall.transform.localScale = Vector3.one * 0.50f;
            var col = mirrorBall.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var mirrorMat = AssetDatabase.LoadAssetAtPath<Material>(MirrorBallMatPath);
            if (mirrorMat != null) mirrorBall.GetComponent<MeshRenderer>().sharedMaterial = mirrorMat;

            var actor = root.AddComponent<SpriteHamsterActor>();
            var so = new SerializedObject(actor);
            so.FindProperty("visualRoot").objectReferenceValue = visualRoot.transform;
            so.FindProperty("mainRenderer").objectReferenceValue = sr;
            so.FindProperty("idleSprite").objectReferenceValue = idle;
            so.FindProperty("danceSprite").objectReferenceValue = dance;
            so.FindProperty("smallWinSprite").objectReferenceValue = small;
            so.FindProperty("mediumWinSprite").objectReferenceValue = medium;
            so.FindProperty("bigWinSprite").objectReferenceValue = big;
            so.FindProperty("missSprite").objectReferenceValue = miss;
            so.FindProperty("jpcPoseSprite").objectReferenceValue = jpc;

            SetSpriteArray(so, "idleFrames", idleFrames);
            SetSpriteArray(so, "danceFrames", danceFrames);
            SetSpriteArray(so, "smallWinFrames", smallFrames);
            SetSpriteArray(so, "mediumWinFrames", mediumFrames);
            SetSpriteArray(so, "bigWinFrames", bigFrames);
            SetSpriteArray(so, "missFrames", missFrames);
            SetSpriteArray(so, "jpcPoseFrames", jpcFrames);

            so.FindProperty("mirrorBallObject").objectReferenceValue = mirrorBall.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int singleCount = (idle != null ? 1 : 0) + (dance != null ? 1 : 0) + (medium != null ? 1 : 0) + (miss != null ? 1 : 0) + (jpc != null ? 1 : 0);
            int seqCount = idleFrames.Length + danceFrames.Length + smallFrames.Length + mediumFrames.Length + bigFrames.Length + missFrames.Length + jpcFrames.Length;

            Debug.Log($"[HamsterPusher] Created 2D Sprite Hamster Prefab at {PrefabPath} (single: {singleCount}/5, sequence frames: {seqCount})");
            EditorUtility.DisplayDialog(
                "2D Sprite Hamster Prefab Created",
                $"2D ハムスター Prefab を生成しました:\n{PrefabPath}\n・単体ポーズPNG: {singleCount}/5\n・連番アニメフレーム: {seqCount} 枚 (Dance: {danceFrames.Length}枚)\n\n次に「HamsterPusher > Setup M1-M4 Complete Prototype」を実行するとステージへ自動反映されます！",
                "OK");
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/" + fileName);
        }

        private static Sprite[] LoadSequenceSprites(string prefix)
        {
            if (!Directory.Exists(SpriteDir)) return Array.Empty<Sprite>();

            string[] files = Directory.GetFiles(SpriteDir, prefix + "*.png");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            var list = new List<Sprite>(files.Length);
            foreach (string file in files)
            {
                string assetPath = file.Replace("\\", "/");
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private static void SetSpriteArray(SerializedObject so, string propertyName, Sprite[] sprites)
        {
            var prop = so.FindProperty(propertyName);
            if (prop == null || !prop.isArray) return;

            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }
    }
}
#endif
