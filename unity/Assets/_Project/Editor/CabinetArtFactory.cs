#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HamsterPusher.Editor
{
    /// <summary>
    /// 外部アセットゼロで、実機メダル筐体用のプロシージャルメッシュ・刻印テクスチャ・法線マップを生成する工場。
    /// </summary>
    public static class CabinetArtFactory
    {
        public static Mesh CreateOrUpdateRimmedCoinMesh(string path, float radius = 0.28f, float height = 0.085f, int segments = 24)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh { name = "CoinMesh_Rim24Seg" };
            }
            else
            {
                mesh.Clear();
            }

            float halfH = height * 0.5f;
            float innerH = halfH * 0.78f;
            float innerR = radius * 0.80f;

            // Top: center(1) + inner ring(seg) + rim inner(seg) + rim outer(seg) = 1 + 3*seg
            // Bottom: same = 1 + 3*seg
            // Side: 4*seg
            int capVerts = 1 + segments * 3;
            int totalVerts = capVerts * 2 + segments * 4;
            int totalTris = (segments * 3 * 2 + segments * 2) * 3;

            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var uvs = new Vector2[totalVerts];
            var tris = new int[totalTris];

            int v = 0;
            int t = 0;

            // Helper to build top (+1) or bottom (-1) face with raised outer rim
            void BuildCap(float sign)
            {
                int centerIdx = v;
                Vector3 capNorm = new Vector3(0f, sign, 0f);

                verts[v] = new Vector3(0f, sign * innerH, 0f);
                norms[v] = capNorm;
                uvs[v] = new Vector2(0.5f, 0.5f);
                v++;

                int innerStart = v;
                for (int i = 0; i < segments; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    float c = Mathf.Cos(a);
                    float s = Mathf.Sin(a);
                    verts[v] = new Vector3(c * innerR, sign * innerH, s * innerR);
                    norms[v] = capNorm;
                    uvs[v] = new Vector2(0.5f + c * 0.40f, 0.5f + s * 0.40f);
                    v++;
                }

                int rimInnerStart = v;
                for (int i = 0; i < segments; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    float c = Mathf.Cos(a);
                    float s = Mathf.Sin(a);
                    verts[v] = new Vector3(c * innerR, sign * halfH, s * innerR);
                    norms[v] = capNorm;
                    uvs[v] = new Vector2(0.5f + c * 0.41f, 0.5f + s * 0.41f);
                    v++;
                }

                int rimOuterStart = v;
                for (int i = 0; i < segments; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    float c = Mathf.Cos(a);
                    float s = Mathf.Sin(a);
                    verts[v] = new Vector3(c * radius, sign * halfH, s * radius);
                    norms[v] = capNorm;
                    uvs[v] = new Vector2(0.5f + c * 0.50f, 0.5f + s * 0.50f);
                    v++;
                }

                for (int i = 0; i < segments; i++)
                {
                    int next = (i + 1) % segments;
                    if (sign > 0f)
                    {
                        // Center disc
                        tris[t++] = centerIdx;
                        tris[t++] = innerStart + next;
                        tris[t++] = innerStart + i;

                        // Rim step + top rim ring
                        tris[t++] = innerStart + i;
                        tris[t++] = innerStart + next;
                        tris[t++] = rimInnerStart + next;
                        tris[t++] = innerStart + i;
                        tris[t++] = rimInnerStart + next;
                        tris[t++] = rimInnerStart + i;

                        tris[t++] = rimInnerStart + i;
                        tris[t++] = rimInnerStart + next;
                        tris[t++] = rimOuterStart + next;
                        tris[t++] = rimInnerStart + i;
                        tris[t++] = rimOuterStart + next;
                        tris[t++] = rimOuterStart + i;
                    }
                    else
                    {
                        tris[t++] = centerIdx;
                        tris[t++] = innerStart + i;
                        tris[t++] = innerStart + next;

                        tris[t++] = innerStart + i;
                        tris[t++] = rimInnerStart + next;
                        tris[t++] = innerStart + next;
                        tris[t++] = innerStart + i;
                        tris[t++] = rimInnerStart + i;
                        tris[t++] = rimInnerStart + next;

                        tris[t++] = rimInnerStart + i;
                        tris[t++] = rimOuterStart + next;
                        tris[t++] = rimInnerStart + next;
                        tris[t++] = rimInnerStart + i;
                        tris[t++] = rimOuterStart + i;
                        tris[t++] = rimOuterStart + next;
                    }
                }
            }

            // Recompute exact triangle array size (cap has 1+2+2 = 5 tris per seg, x2 caps + 2 side tris per seg = 12 tris/seg)
            tris = new int[segments * 12 * 3];
            BuildCap(1f);
            BuildCap(-1f);

            // Outer cylindrical side
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = (((i + 1) % segments) / (float)segments) * Mathf.PI * 2f;
                Vector3 n0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 n1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));

                int i0 = v;
                verts[v] = new Vector3(n0.x * radius, halfH, n0.z * radius); norms[v] = n0; uvs[v] = new Vector2(0f, 1f); v++;
                verts[v] = new Vector3(n1.x * radius, halfH, n1.z * radius); norms[v] = n1; uvs[v] = new Vector2(1f, 1f); v++;
                verts[v] = new Vector3(n0.x * radius, -halfH, n0.z * radius); norms[v] = n0; uvs[v] = new Vector2(0f, 0f); v++;
                verts[v] = new Vector3(n1.x * radius, -halfH, n1.z * radius); norms[v] = n1; uvs[v] = new Vector2(1f, 0f); v++;

                tris[t++] = i0 + 1;
                tris[t++] = i0;
                tris[t++] = i0 + 2;
                tris[t++] = i0 + 1;
                tris[t++] = i0 + 2;
                tris[t++] = i0 + 3;
            }

            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();

            if (isNew)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static void GenerateCoinTextures(string albedoPath, string normalPath, Color baseTint, Color accentTint, bool embossTenDigit = false)
        {
            const int size = 256;
            var heightMap = new float[size * size];
            var albedoTex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)(size - 1)) * 2f - 1f;
                    float v = (y / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u);

                    float h = 0.45f;

                    // Outer raised rim + milled ridges
                    if (r > 0.78f && r <= 0.99f)
                    {
                        float ridges = 0.5f + 0.5f * Mathf.Sin(ang * 48f);
                        h = 0.85f + ridges * 0.12f;
                    }
                    // Inner decorative dotted ring
                    else if (r > 0.64f && r < 0.73f)
                    {
                        float dots = Mathf.Sin(ang * 24f);
                        if (dots > 0.35f) h = 0.75f;
                    }
                    // Center emblem: crisp "10" for high-value red coin, or cute paw for normal coin
                    else if (r <= 0.58f)
                    {
                        if (embossTenDigit)
                        {
                            // "1" on the left (u around -0.26)
                            bool stem1 = u > -0.34f && u < -0.18f && v > -0.34f && v < 0.34f;
                            bool cap1 = u > -0.42f && u < -0.18f && v > 0.18f && v < 0.34f;
                            bool base1 = u > -0.42f && u < -0.10f && v > -0.34f && v < -0.20f;

                            // "0" on the right (centered at u = +0.20, v = 0)
                            float dx0 = (u - 0.20f) / 0.24f;
                            float dy0 = v / 0.33f;
                            float d0 = Mathf.Sqrt(dx0 * dx0 + dy0 * dy0);
                            bool ring0 = d0 <= 1.0f && d0 >= 0.46f;

                            if (stem1 || cap1 || base1 || ring0)
                            {
                                h = 0.94f;
                            }
                        }
                        else if (r <= 0.52f)
                        {
                            // Main pad
                            float padDist = Vector2.Distance(new Vector2(u, v + 0.10f), Vector2.zero);
                            if (padDist < 0.22f) h = 0.88f;

                            // 3 toe beans
                            if (Vector2.Distance(new Vector2(u, v), new Vector2(-0.18f, 0.18f)) < 0.095f) h = 0.88f;
                            if (Vector2.Distance(new Vector2(u, v), new Vector2(0.00f, 0.25f)) < 0.10f) h = 0.88f;
                            if (Vector2.Distance(new Vector2(u, v), new Vector2(0.18f, 0.18f)) < 0.095f) h = 0.88f;
                        }
                    }

                    heightMap[y * size + x] = h;
                    Color c = Color.Lerp(baseTint * 0.82f, accentTint, Mathf.InverseLerp(0.42f, 0.92f, h));
                    albedoTex.SetPixel(x, y, c);
                }
            }

            albedoTex.Apply();
            SavePng(albedoTex, albedoPath, isNormalMap: false);
            Object.DestroyImmediate(albedoTex);

            // Generate Normal Map from heightMap
            var normalTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float strength = 3.2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int xm = Mathf.Max(0, x - 1);
                    int xp = Mathf.Min(size - 1, x + 1);
                    int ym = Mathf.Max(0, y - 1);
                    int yp = Mathf.Min(size - 1, y + 1);

                    float dx = (heightMap[y * size + xp] - heightMap[y * size + xm]) * strength;
                    float dy = (heightMap[yp * size + x] - heightMap[ym * size + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    normalTex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }

            normalTex.Apply();
            SavePng(normalTex, normalPath, isNormalMap: true);
            Object.DestroyImmediate(normalTex);
        }

        /// <summary>
        /// 既存の可愛いハムスター透過PNGとひまわりクリーム背景＋ゴールド枠を合成し、
        /// Android ホーム画面用の 512x512 アプリアイコンを自動生成する。
        /// </summary>
        public static Texture2D GenerateAppIcon(string sourceHamsterAssetPath, string outputIconAssetPath)
        {
            const int size = 512;
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false);

            // 1. Warm sunflower radial gradient + cute sunburst + golden ring frame
            Color centerCol = new Color(1.00f, 0.97f, 0.82f, 1f);
            Color edgeCol = new Color(1.00f, 0.74f, 0.26f, 1f);
            Color rayCol = new Color(1.00f, 0.88f, 0.44f, 1f);
            Color goldRim = new Color(0.98f, 0.76f, 0.16f, 1f);
            Color chocoRim = new Color(0.42f, 0.21f, 0.08f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)(size - 1)) * 2f - 1f;
                    float v = (y / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u);

                    Color c = Color.Lerp(centerCol, edgeCol, Mathf.Clamp01(r * 0.88f));
                    float ray = Mathf.Sin(ang * 12f);
                    if (ray > 0f)
                    {
                        c = Color.Lerp(c, rayCol, ray * 0.28f);
                    }

                    // Cute circular frame near outer border
                    if (r > 0.88f && r < 0.96f)
                    {
                        c = goldRim;
                    }
                    else if ((r >= 0.85f && r <= 0.88f) || r >= 0.96f)
                    {
                        c = chocoRim;
                    }

                    icon.SetPixel(x, y, c);
                }
            }

            // 2. Composite cute hamster sprite centered on the icon
            if (File.Exists(sourceHamsterAssetPath))
            {
                byte[] pngBytes = File.ReadAllBytes(sourceHamsterAssetPath);
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (src.LoadImage(pngBytes))
                {
                    int sw = src.width;
                    int sh = src.height;
                    int margin = 44;
                    int drawSize = size - margin * 2;
                    for (int dy = 0; dy < drawSize; dy++)
                    {
                        float sv = dy / (float)(drawSize - 1);
                        for (int dx = 0; dx < drawSize; dx++)
                        {
                            float su = dx / (float)(drawSize - 1);
                            Color sc = src.GetPixelBilinear(su, sv);
                            if (sc.a > 0.01f)
                            {
                                int tx = margin + dx;
                                int ty = margin + dy;
                                Color bg = icon.GetPixel(tx, ty);
                                Color blended = Color.Lerp(bg, new Color(sc.r, sc.g, sc.b, 1f), sc.a);
                                blended.a = 1f;
                                icon.SetPixel(tx, ty, blended);
                            }
                        }
                    }
                }
                Object.DestroyImmediate(src);
            }

            icon.Apply();
            SavePng(icon, outputIconAssetPath, isNormalMap: false);
            Object.DestroyImmediate(icon);

            var importer = AssetImporter.GetAtPath(outputIconAssetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(outputIconAssetPath);
        }

        public static void GenerateDeckTexture(string path, Color darkColor, Color lightColor, bool diamondPattern)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float pattern;

                    if (diamondPattern)
                    {
                        float gx = Mathf.Abs(Mathf.Repeat(u * 8f, 1f) - 0.5f);
                        float gy = Mathf.Abs(Mathf.Repeat(v * 8f, 1f) - 0.5f);
                        float d = gx + gy;
                        pattern = d < 0.28f ? 1f : (d < 0.34f ? 0.5f : 0f);
                    }
                    else
                    {
                        // Brushed metal hairline + subtle stripes
                        float stripe = Mathf.Sin(u * Mathf.PI * 16f) * 0.15f + 0.5f;
                        float grain = Mathf.PerlinNoise(u * 60f, v * 8f) * 0.35f;
                        pattern = Mathf.Clamp01(stripe + grain - 0.15f);
                    }

                    tex.SetPixel(x, y, Color.Lerp(darkColor, lightColor, pattern));
                }
            }

            tex.Apply();
            SavePng(tex, path, isNormalMap: false, wrapRepeat: true);
            Object.DestroyImmediate(tex);
        }

        public static void GenerateBackboardTexture(string path)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color deepNavy = new Color(0.09f, 0.13f, 0.24f);
            Color royalBlue = new Color(0.16f, 0.26f, 0.48f);
            Color warmGold = new Color(0.95f, 0.78f, 0.28f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)(size - 1)) * 2f - 1f;
                    float v = (y / (float)(size - 1)) * 2f - 1f;
                    float ang = Mathf.Atan2(v + 0.5f, u);
                    float rays = Mathf.Sin(ang * 12f) > 0f ? 1f : 0f;

                    Color c = Color.Lerp(deepNavy, royalBlue, rays * 0.55f + (1f - Mathf.Clamp01(Mathf.Abs(v))) * 0.35f);

                    // Gold decorative border frame
                    if (Mathf.Abs(u) > 0.90f || Mathf.Abs(v) > 0.88f)
                    {
                        c = warmGold;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            SavePng(tex, path, isNormalMap: false);
            Object.DestroyImmediate(tex);
        }

        public static void GenerateGlowParticleTexture(string path)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)(size - 1)) * 2f - 1f;
                    float v = (y / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);

                    // Bright circular core + 4-point sparkle cross
                    float core = Mathf.Clamp01(1f - r * 1.15f);
                    core = core * core;
                    float crossX = Mathf.Clamp01(1f - Mathf.Abs(u) * 5.5f) * Mathf.Clamp01(1f - Mathf.Abs(v) * 1.05f);
                    float crossY = Mathf.Clamp01(1f - Mathf.Abs(v) * 5.5f) * Mathf.Clamp01(1f - Mathf.Abs(u) * 1.05f);
                    float alpha = Mathf.Clamp01(core + Mathf.Max(crossX, crossY) * 0.75f);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            SavePng(tex, path, isNormalMap: false);
            Object.DestroyImmediate(tex);
        }

        private static void SavePng(Texture2D tex, string assetPath, bool isNormalMap, bool wrapRepeat = false)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = wrapRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
