using System.Collections.Generic;
using HamsterPusher.Audio;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Core
{
    public enum CageItemSlot
    {
        LeftDecor,
        RightDecor,
        StageTheme
    }

    public readonly struct CageShopItem
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly CageItemSlot Slot;
        public readonly int Price;
        public readonly string BonusText;

        public CageShopItem(string id, string displayName, CageItemSlot slot, int price, string bonusText = "")
        {
            Id = id;
            DisplayName = displayName;
            Slot = slot;
            Price = price;
            BonusText = bonusText;
        }
    }

    /// <summary>
    /// 増やしたコインでハムスターのケージ・ステージ用アイテムを購入し、
    /// リアルタイムに置き換え（着せ替え）できるショップ＆装飾マネージャー。
    /// </summary>
    public class CageShopManager : MonoBehaviour
    {
        public const string DefaultLeftId = "left_none";
        public const string DefaultRightId = "right_none";
        public const string DefaultThemeId = "theme_royal";

        [Header("References")]
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private SaveDataManager saveDataManager;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private ArcadeVfxManager vfxManager;

        [Header("Scene Anchors & Theme Targets")]
        [SerializeField] private Transform leftDecorAnchor;
        [SerializeField] private Transform rightDecorAnchor;
        [SerializeField] private MeshRenderer stagePlatformRenderer;
        [SerializeField] private MeshRenderer[] sideCoverRenderers;

        private static readonly CageShopItem[] CatalogItems =
        {
            // Left Decor Slot (Ball Spawn Speed Bonus)
            new CageShopItem(DefaultLeftId, "なし", CageItemSlot.LeftDecor, 0, "効果なし"),
            new CageShopItem("left_sunflower", "ひまわり鉢植え", CageItemSlot.LeftDecor, 300, "ボール出現 +10%"),
            new CageShopItem("left_wheel_wood", "木製回し車", CageItemSlot.LeftDecor, 800, "ボール出現 +25%"),
            new CageShopItem("left_wheel_gold", "黄金回し車", CageItemSlot.LeftDecor, 2500, "ボール出現 +50%"),

            // Right Decor Slot (Progressive JP Increment Bonus)
            new CageShopItem(DefaultRightId, "なし", CageItemSlot.RightDecor, 0, "効果なし"),
            new CageShopItem("right_seed_bowl", "種の山盛り皿", CageItemSlot.RightDecor, 400, "JP加算 +15%"),
            new CageShopItem("right_house", "ハムのおうち", CageItemSlot.RightDecor, 1200, "JP加算 +30%"),
            new CageShopItem("right_treasure", "ゴールド宝箱", CageItemSlot.RightDecor, 3000, "JP加算 +60%"),

            // Stage & Cage Theme Slot (Coin Tower & All-round Bonus)
            new CageShopItem(DefaultThemeId, "ロイヤル(初期)", CageItemSlot.StageTheme, 0, "標準設定"),
            new CageShopItem("theme_sunflower", "ひまわりパーク", CageItemSlot.StageTheme, 600, "タワー出現 +15%"),
            new CageShopItem("theme_pastel", "パステルスイーツ", CageItemSlot.StageTheme, 1500, "タワー出現 +30%"),
            new CageShopItem("theme_vip", "スーパーVIP金", CageItemSlot.StageTheme, 5000, "全ボーナス +20%"),
        };

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private readonly HashSet<string> _ownedIds = new HashSet<string> { DefaultLeftId, DefaultRightId, DefaultThemeId };
        private readonly List<Transform> _spinningTransforms = new List<Transform>(4);
        private readonly List<Material> _runtimeMaterials = new List<Material>(16);
        private MaterialPropertyBlock _themeMpb;

        private GameObject _currentLeftObj;
        private GameObject _currentRightObj;

        public IReadOnlyList<CageShopItem> Catalog => CatalogItems;
        public string EquippedLeftId { get; private set; } = DefaultLeftId;
        public string EquippedRightId { get; private set; } = DefaultRightId;
        public string EquippedThemeId { get; private set; } = DefaultThemeId;

        /// <summary>装備中アイテムによるボール出現スピード倍率（1.0 = 標準）</summary>
        public float BallSpawnSpeedMultiplier
        {
            get
            {
                float mult = EquippedLeftId switch
                {
                    "left_sunflower" => 1.10f,
                    "left_wheel_wood" => 1.25f,
                    "left_wheel_gold" => 1.50f,
                    _ => 1.00f
                };
                if (EquippedThemeId == "theme_vip") mult += 0.20f;
                return mult;
            }
        }

        /// <summary>装備中アイテムによるプログレッシブJP加算倍率（1.0 = 標準）</summary>
        public float JpIncrementMultiplier
        {
            get
            {
                float mult = EquippedRightId switch
                {
                    "right_seed_bowl" => 1.15f,
                    "right_house" => 1.30f,
                    "right_treasure" => 1.60f,
                    _ => 1.00f
                };
                if (EquippedThemeId == "theme_vip") mult += 0.20f;
                return mult;
            }
        }

        /// <summary>装備中テーマによるコインタワー出現確率の加算ボーナス</summary>
        public float TowerChanceBonus => EquippedThemeId switch
        {
            "theme_sunflower" => 0.15f,
            "theme_pastel" => 0.30f,
            "theme_vip" => 0.20f,
            _ => 0f
        };

        private void Awake()
        {
            _themeMpb = new MaterialPropertyBlock();
            EnsureDefaultOwned();
        }

        private void Start()
        {
            ApplyAllEquippedVisuals();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _runtimeMaterials.Count; i++)
            {
                if (_runtimeMaterials[i] != null) Destroy(_runtimeMaterials[i]);
            }
            _runtimeMaterials.Clear();
        }

        private void Update()
        {
            if (_spinningTransforms.Count == 0) return;
            float dt = Time.deltaTime;
            for (int i = _spinningTransforms.Count - 1; i >= 0; i--)
            {
                if (_spinningTransforms[i] == null)
                {
                    _spinningTransforms.RemoveAt(i);
                    continue;
                }
                _spinningTransforms[i].Rotate(Vector3.right, 150f * dt, Space.Self);
            }
        }

        private void EnsureDefaultOwned()
        {
            _ownedIds.Add(DefaultLeftId);
            _ownedIds.Add(DefaultRightId);
            _ownedIds.Add(DefaultThemeId);
        }

        public bool IsOwned(string itemId) => _ownedIds.Contains(itemId);

        public bool IsEquipped(CageShopItem item)
        {
            return item.Slot switch
            {
                CageItemSlot.LeftDecor => EquippedLeftId == item.Id,
                CageItemSlot.RightDecor => EquippedRightId == item.Id,
                CageItemSlot.StageTheme => EquippedThemeId == item.Id,
                _ => false
            };
        }

        public List<string> ExportOwnedIds() => new List<string>(_ownedIds);

        public void ApplyLoadedShopState(List<string> ownedIds, string leftId, string rightId, string themeId)
        {
            _ownedIds.Clear();
            EnsureDefaultOwned();
            if (ownedIds != null)
            {
                for (int i = 0; i < ownedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ownedIds[i])) _ownedIds.Add(ownedIds[i]);
                }
            }

            EquippedLeftId = !string.IsNullOrEmpty(leftId) && _ownedIds.Contains(leftId) ? leftId : DefaultLeftId;
            EquippedRightId = !string.IsNullOrEmpty(rightId) && _ownedIds.Contains(rightId) ? rightId : DefaultRightId;
            EquippedThemeId = !string.IsNullOrEmpty(themeId) && _ownedIds.Contains(themeId) ? themeId : DefaultThemeId;

            ApplyAllEquippedVisuals();
        }

        public void ResetToDefaults()
        {
            _ownedIds.Clear();
            EnsureDefaultOwned();
            EquippedLeftId = DefaultLeftId;
            EquippedRightId = DefaultRightId;
            EquippedThemeId = DefaultThemeId;
            ApplyAllEquippedVisuals();
        }

        public bool TryPurchaseOrEquip(CageShopItem item)
        {
            if (IsOwned(item.Id))
            {
                EquipInternal(item);
                audioManager?.PlayChuckerHit();
                saveDataManager?.Save();
                return true;
            }

            if (sessionState == null || !sessionState.TrySpendCoins(item.Price))
            {
                audioManager?.PlayMiss();
                return false;
            }

            _ownedIds.Add(item.Id);
            EquipInternal(item);
            audioManager?.PlayBigWin();
            vfxManager?.PlayStageBurst(32);
            saveDataManager?.Save();
            return true;
        }

        private void EquipInternal(CageShopItem item)
        {
            switch (item.Slot)
            {
                case CageItemSlot.LeftDecor:
                    EquippedLeftId = item.Id;
                    RebuildLeftDecor();
                    break;
                case CageItemSlot.RightDecor:
                    EquippedRightId = item.Id;
                    RebuildRightDecor();
                    break;
                case CageItemSlot.StageTheme:
                    EquippedThemeId = item.Id;
                    ApplyThemeVisual();
                    break;
            }
        }

        public void ApplyAllEquippedVisuals()
        {
            RebuildLeftDecor();
            RebuildRightDecor();
            ApplyThemeVisual();
        }

        private void RebuildLeftDecor()
        {
            if (_currentLeftObj != null)
            {
                Destroy(_currentLeftObj);
                _currentLeftObj = null;
            }

            if (leftDecorAnchor == null || EquippedLeftId == DefaultLeftId) return;

            _currentLeftObj = EquippedLeftId switch
            {
                "left_sunflower" => BuildSunflowerPot(leftDecorAnchor),
                "left_wheel_wood" => BuildHamsterWheel(leftDecorAnchor, isGold: false),
                "left_wheel_gold" => BuildHamsterWheel(leftDecorAnchor, isGold: true),
                _ => null
            };
        }

        private void RebuildRightDecor()
        {
            if (_currentRightObj != null)
            {
                Destroy(_currentRightObj);
                _currentRightObj = null;
            }

            if (rightDecorAnchor == null || EquippedRightId == DefaultRightId) return;

            _currentRightObj = EquippedRightId switch
            {
                "right_seed_bowl" => BuildSeedBowl(rightDecorAnchor),
                "right_house" => BuildHamsterHouse(rightDecorAnchor),
                "right_treasure" => BuildTreasureChest(rightDecorAnchor),
                _ => null
            };
        }

        private void ApplyThemeVisual()
        {
            Color stageColor;
            Color deckColor;
            switch (EquippedThemeId)
            {
                case "theme_sunflower":
                    stageColor = new Color(0.24f, 0.62f, 0.22f);
                    deckColor = new Color(0.18f, 0.48f, 0.20f);
                    break;
                case "theme_pastel":
                    stageColor = new Color(0.95f, 0.62f, 0.76f);
                    deckColor = new Color(0.92f, 0.74f, 0.82f);
                    break;
                case "theme_vip":
                    stageColor = new Color(0.95f, 0.76f, 0.20f);
                    deckColor = new Color(0.72f, 0.56f, 0.16f);
                    break;
                default:
                    stageColor = new Color(0.45f, 0.12f, 0.18f);
                    deckColor = new Color(0.13f, 0.15f, 0.21f);
                    break;
            }

            ApplyRendererTint(stagePlatformRenderer, stageColor);
            if (sideCoverRenderers != null)
            {
                for (int i = 0; i < sideCoverRenderers.Length; i++)
                {
                    ApplyRendererTint(sideCoverRenderers[i], deckColor);
                }
            }
        }

        private void ApplyRendererTint(MeshRenderer r, Color color)
        {
            if (r == null) return;
            r.GetPropertyBlock(_themeMpb);
            _themeMpb.SetColor(BaseColorId, color);
            _themeMpb.SetColor(ColorId, color);
            r.SetPropertyBlock(_themeMpb);
        }

        // --- Procedural 3D Cage Decor Builders (Zero External Dependencies) ---

        private GameObject BuildSunflowerPot(Transform parent)
        {
            var root = new GameObject("Decor_SunflowerPot");
            root.transform.SetParent(parent, false);

            var matPot = MakeMat(new Color(0.76f, 0.36f, 0.18f), 0.1f, 0.35f);
            var matGreen = MakeMat(new Color(0.22f, 0.66f, 0.24f), 0.05f, 0.3f);
            var matPetal = MakeMat(new Color(1.0f, 0.85f, 0.12f), 0.1f, 0.4f, new Color(0.5f, 0.4f, 0.05f));
            var matCenter = MakeMat(new Color(0.32f, 0.18f, 0.08f), 0.05f, 0.2f);

            MakePart(PrimitiveType.Cylinder, "Pot", root.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.42f, 0.18f, 0.42f), matPot);
            MakePart(PrimitiveType.Cylinder, "Stem", root.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.08f, 0.32f, 0.08f), matGreen);
            var leafL = MakePart(PrimitiveType.Sphere, "LeafL", root.transform, new Vector3(-0.16f, 0.48f, 0f), new Vector3(0.26f, 0.08f, 0.14f), matGreen);
            leafL.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            var leafR = MakePart(PrimitiveType.Sphere, "LeafR", root.transform, new Vector3(0.16f, 0.52f, 0f), new Vector3(0.26f, 0.08f, 0.14f), matGreen);
            leafR.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);

            var head = new GameObject("FlowerHead");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.84f, -0.04f);
            head.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            MakePart(PrimitiveType.Sphere, "Center", head.transform, Vector3.zero, new Vector3(0.28f, 0.28f, 0.12f), matCenter);

            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0.02f);
                MakePart(PrimitiveType.Sphere, $"Petal_{i}", head.transform, p, new Vector3(0.16f, 0.16f, 0.07f), matPetal);
            }
            return root;
        }

        private GameObject BuildHamsterWheel(Transform parent, bool isGold)
        {
            var root = new GameObject(isGold ? "Decor_GoldenWheel" : "Decor_WoodWheel");
            root.transform.SetParent(parent, false);

            var matBase = isGold
                ? MakeMat(new Color(0.98f, 0.80f, 0.18f), 0.90f, 0.82f, new Color(0.6f, 0.45f, 0.05f))
                : MakeMat(new Color(0.76f, 0.54f, 0.30f), 0.1f, 0.35f);
            var matRim = isGold
                ? MakeMat(new Color(1.0f, 0.90f, 0.35f), 0.92f, 0.88f, new Color(0.8f, 0.65f, 0.1f))
                : MakeMat(new Color(0.88f, 0.68f, 0.42f), 0.1f, 0.35f);

            MakePart(PrimitiveType.Cube, "StandBase", root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.45f, 0.10f, 0.62f), matBase);
            MakePart(PrimitiveType.Cylinder, "StandPost", root.transform, new Vector3(-0.18f, 0.32f, 0f), new Vector3(0.08f, 0.28f, 0.08f), matBase);

            var spinner = new GameObject("WheelSpinner");
            spinner.transform.SetParent(root.transform, false);
            spinner.transform.localPosition = new Vector3(0.04f, 0.50f, 0f);
            _spinningTransforms.Add(spinner.transform);

            for (int i = 0; i < 10; i++)
            {
                float a = (i / 10f) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(0f, Mathf.Cos(a) * 0.34f, Mathf.Sin(a) * 0.34f);
                var rung = MakePart(PrimitiveType.Cube, $"Rung_{i}", spinner.transform, pos, new Vector3(0.28f, 0.08f, 0.14f), matRim);
                rung.transform.localRotation = Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f);
            }
            return root;
        }

        private GameObject BuildSeedBowl(Transform parent)
        {
            var root = new GameObject("Decor_SeedBowl");
            root.transform.SetParent(parent, false);

            var matBowl = MakeMat(new Color(0.95f, 0.45f, 0.25f), 0.15f, 0.6f);
            var matSeed = MakeMat(new Color(0.22f, 0.20f, 0.18f), 0.1f, 0.3f);
            var matStripe = MakeMat(new Color(0.88f, 0.84f, 0.72f), 0.1f, 0.3f);

            MakePart(PrimitiveType.Cylinder, "Bowl", root.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.62f, 0.14f, 0.62f), matBowl);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 1.4f;
                float r = (i % 3) * 0.10f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0.28f + (i % 2) * 0.05f, Mathf.Sin(a) * r);
                var s = MakePart(PrimitiveType.Sphere, $"Seed_{i}", root.transform, p, new Vector3(0.10f, 0.18f, 0.08f), i % 2 == 0 ? matSeed : matStripe);
                s.transform.localRotation = Quaternion.Euler(20f * i, 35f * i, 15f);
            }
            return root;
        }

        private GameObject BuildHamsterHouse(Transform parent)
        {
            var root = new GameObject("Decor_HamsterHouse");
            root.transform.SetParent(parent, false);

            var matWall = MakeMat(new Color(0.92f, 0.76f, 0.52f), 0.05f, 0.3f);
            var matRoof = MakeMat(new Color(0.86f, 0.28f, 0.24f), 0.1f, 0.4f);
            var matDoor = MakeMat(new Color(0.18f, 0.12f, 0.08f), 0.0f, 0.1f);

            MakePart(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.62f, 0.52f, 0.58f), matWall);
            MakePart(PrimitiveType.Sphere, "DoorHole", root.transform, new Vector3(0f, 0.16f, -0.28f), new Vector3(0.24f, 0.28f, 0.06f), matDoor);
            var roofL = MakePart(PrimitiveType.Cube, "RoofL", root.transform, new Vector3(-0.20f, 0.62f, 0f), new Vector3(0.46f, 0.08f, 0.68f), matRoof);
            roofL.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);
            var roofR = MakePart(PrimitiveType.Cube, "RoofR", root.transform, new Vector3(0.20f, 0.62f, 0f), new Vector3(0.46f, 0.08f, 0.68f), matRoof);
            roofR.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);
            return root;
        }

        private GameObject BuildTreasureChest(Transform parent)
        {
            var root = new GameObject("Decor_TreasureChest");
            root.transform.SetParent(parent, false);

            var matWood = MakeMat(new Color(0.38f, 0.20f, 0.10f), 0.2f, 0.45f);
            var matGold = MakeMat(new Color(1.0f, 0.82f, 0.18f), 0.92f, 0.86f, new Color(0.75f, 0.55f, 0.08f));

            MakePart(PrimitiveType.Cube, "ChestBase", root.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.66f, 0.42f, 0.48f), matWood);
            MakePart(PrimitiveType.Cube, "ChestBand", root.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.69f, 0.10f, 0.51f), matGold);
            var lid = MakePart(PrimitiveType.Cube, "ChestLidOpen", root.transform, new Vector3(0f, 0.52f, 0.16f), new Vector3(0.66f, 0.14f, 0.44f), matWood);
            lid.transform.localRotation = Quaternion.Euler(-48f, 0f, 0f);
            MakePart(PrimitiveType.Sphere, "GoldPile", root.transform, new Vector3(0f, 0.44f, -0.02f), new Vector3(0.54f, 0.22f, 0.36f), matGold);
            return root;
        }

        private GameObject MakePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private Material MakeMat(Color color, float metallic, float smoothness, Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard")
                ?? Shader.Find("Sprites/Default");
            if (shader == null) return null;
            var mat = new Material(shader);
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            else mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emission.Value);
            }
            _runtimeMaterials.Add(mat);
            return mat;
        }
    }
}
