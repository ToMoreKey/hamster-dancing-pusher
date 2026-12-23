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
            // Left Decor Slot (10 items: Ball Spawn Speed Bonus)
            new CageShopItem(DefaultLeftId, "なし", CageItemSlot.LeftDecor, 0, "効果なし"),
            new CageShopItem("left_sunflower", "ひまわり鉢植え", CageItemSlot.LeftDecor, 300, "ボール出現 +10%"),
            new CageShopItem("left_wheel_wood", "木製回し車", CageItemSlot.LeftDecor, 800, "ボール出現 +25%"),
            new CageShopItem("left_tunnel_rainbow", "虹のトンネル", CageItemSlot.LeftDecor, 1400, "ボール出現 +35%"),
            new CageShopItem("left_carrot_slide", "にんじんすべり台", CageItemSlot.LeftDecor, 2000, "ボール出現 +42%"),
            new CageShopItem("left_wheel_gold", "黄金回し車", CageItemSlot.LeftDecor, 2800, "ボール出現 +50%"),
            new CageShopItem("left_music_box", "オルゴールタワー", CageItemSlot.LeftDecor, 4000, "ボール出現 +60%"),
            new CageShopItem("left_ferris_wheel", "ミニ観覧車", CageItemSlot.LeftDecor, 6000, "ボール出現 +75%"),
            new CageShopItem("left_sunflower_tower", "巨大ひまわり塔", CageItemSlot.LeftDecor, 9000, "ボール出現 +90%"),
            new CageShopItem("left_crystal_castle", "クリスタルお城", CageItemSlot.LeftDecor, 15000, "ボール出現 +120%"),

            // Right Decor Slot (10 items: Progressive JP Increment Bonus)
            new CageShopItem(DefaultRightId, "なし", CageItemSlot.RightDecor, 0, "効果なし"),
            new CageShopItem("right_seed_bowl", "種の山盛り皿", CageItemSlot.RightDecor, 400, "JP加算 +15%"),
            new CageShopItem("right_house", "ハムのおうち", CageItemSlot.RightDecor, 1200, "JP加算 +30%"),
            new CageShopItem("right_cake_stand", "いちごケーキ台", CageItemSlot.RightDecor, 2000, "JP加算 +45%"),
            new CageShopItem("right_treasure", "ゴールド宝箱", CageItemSlot.RightDecor, 3000, "JP加算 +60%"),
            new CageShopItem("right_cafe", "ひまわりカフェ", CageItemSlot.RightDecor, 4500, "JP加算 +75%"),
            new CageShopItem("right_crown_cushion", "王冠クッション", CageItemSlot.RightDecor, 6500, "JP加算 +90%"),
            new CageShopItem("right_fountain", "コインの噴水", CageItemSlot.RightDecor, 9500, "JP加算 +110%"),
            new CageShopItem("right_trophy", "伝説のトロフィー", CageItemSlot.RightDecor, 13000, "JP加算 +135%"),
            new CageShopItem("right_ham_palace", "黄金ハム宮殿", CageItemSlot.RightDecor, 20000, "JP加算 +160%"),

            // Stage & Cage Theme Slot (10 items: Coin Tower & All-round Bonus)
            new CageShopItem(DefaultThemeId, "ロイヤル(初期)", CageItemSlot.StageTheme, 0, "標準設定"),
            new CageShopItem("theme_sunflower", "ひまわりパーク", CageItemSlot.StageTheme, 600, "タワー出現 +15%"),
            new CageShopItem("theme_pastel", "パステルスイーツ", CageItemSlot.StageTheme, 1500, "タワー出現 +30%"),
            new CageShopItem("theme_sakura", "桜スプリング", CageItemSlot.StageTheme, 2500, "タワー出現 +40%"),
            new CageShopItem("theme_ocean", "マリンオーシャン", CageItemSlot.StageTheme, 3800, "タワー出現 +50%"),
            new CageShopItem("theme_forest", "森のピクニック", CageItemSlot.StageTheme, 5200, "タワー出現 +60%"),
            new CageShopItem("theme_circus", "星空ナイトサーカス", CageItemSlot.StageTheme, 7000, "全ボーナス +15%"),
            new CageShopItem("theme_halloween", "かぼちゃパーティー", CageItemSlot.StageTheme, 9500, "全ボーナス +22%"),
            new CageShopItem("theme_vip", "スーパーVIP金", CageItemSlot.StageTheme, 12000, "全ボーナス +30%"),
            new CageShopItem("theme_rainbow", "レインボー伝説", CageItemSlot.StageTheme, 20000, "全ボーナス +45%"),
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

        public int PurchasedItemCount => Mathf.Max(0, _ownedIds.Count - 3);

        private float ThemeAllBonus => EquippedThemeId switch
        {
            "theme_circus" => 0.15f,
            "theme_halloween" => 0.22f,
            "theme_vip" => 0.30f,
            "theme_rainbow" => 0.45f,
            _ => 0f
        };

        /// <summary>装備中アイテムによるボール出現スピード倍率（1.0 = 標準）</summary>
        public float BallSpawnSpeedMultiplier
        {
            get
            {
                float mult = EquippedLeftId switch
                {
                    "left_sunflower" => 1.10f,
                    "left_wheel_wood" => 1.25f,
                    "left_tunnel_rainbow" => 1.35f,
                    "left_carrot_slide" => 1.42f,
                    "left_wheel_gold" => 1.50f,
                    "left_music_box" => 1.60f,
                    "left_ferris_wheel" => 1.75f,
                    "left_sunflower_tower" => 1.90f,
                    "left_crystal_castle" => 2.20f,
                    _ => 1.00f
                };
                return mult + ThemeAllBonus;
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
                    "right_cake_stand" => 1.45f,
                    "right_treasure" => 1.60f,
                    "right_cafe" => 1.75f,
                    "right_crown_cushion" => 1.90f,
                    "right_fountain" => 2.10f,
                    "right_trophy" => 2.35f,
                    "right_ham_palace" => 2.60f,
                    _ => 1.00f
                };
                return mult + ThemeAllBonus;
            }
        }

        /// <summary>装備中テーマによるコインタワー出現確率の加算ボーナス</summary>
        public float TowerChanceBonus => EquippedThemeId switch
        {
            "theme_sunflower" => 0.15f,
            "theme_pastel" => 0.30f,
            "theme_sakura" => 0.40f,
            "theme_ocean" => 0.50f,
            "theme_forest" => 0.60f,
            "theme_circus" => 0.15f,
            "theme_halloween" => 0.22f,
            "theme_vip" => 0.30f,
            "theme_rainbow" => 0.45f,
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

            // レインボー伝説テーマはリアルタイムで虹色に変化！
            if (EquippedThemeId == "theme_rainbow")
            {
                float h = Mathf.Repeat(Time.time * 0.12f, 1f);
                ApplyRendererTint(stagePlatformRenderer, Color.HSVToRGB(h, 0.55f, 0.92f));
                if (sideCoverRenderers != null)
                {
                    Color deckCol = Color.HSVToRGB(Mathf.Repeat(h + 0.18f, 1f), 0.50f, 0.78f);
                    for (int i = 0; i < sideCoverRenderers.Length; i++)
                    {
                        ApplyRendererTint(sideCoverRenderers[i], deckCol);
                    }
                }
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
                "left_tunnel_rainbow" => BuildRainbowTunnel(leftDecorAnchor),
                "left_carrot_slide" => BuildCarrotSlide(leftDecorAnchor),
                "left_wheel_gold" => BuildHamsterWheel(leftDecorAnchor, isGold: true),
                "left_music_box" => BuildMusicBoxTower(leftDecorAnchor),
                "left_ferris_wheel" => BuildMiniFerrisWheel(leftDecorAnchor),
                "left_sunflower_tower" => BuildGiantSunflowerTower(leftDecorAnchor),
                "left_crystal_castle" => BuildCrystalCastle(leftDecorAnchor),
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
                "right_cake_stand" => BuildCakeStand(rightDecorAnchor),
                "right_treasure" => BuildTreasureChest(rightDecorAnchor),
                "right_cafe" => BuildSunflowerCafe(rightDecorAnchor),
                "right_crown_cushion" => BuildCrownCushion(rightDecorAnchor),
                "right_fountain" => BuildCoinFountain(rightDecorAnchor),
                "right_trophy" => BuildLegendTrophy(rightDecorAnchor),
                "right_ham_palace" => BuildGoldenPalace(rightDecorAnchor),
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
                case "theme_sakura":
                    stageColor = new Color(0.98f, 0.74f, 0.84f);
                    deckColor = new Color(0.92f, 0.56f, 0.68f);
                    break;
                case "theme_ocean":
                    stageColor = new Color(0.14f, 0.56f, 0.86f);
                    deckColor = new Color(0.10f, 0.40f, 0.68f);
                    break;
                case "theme_forest":
                    stageColor = new Color(0.32f, 0.58f, 0.30f);
                    deckColor = new Color(0.46f, 0.34f, 0.20f);
                    break;
                case "theme_circus":
                    stageColor = new Color(0.22f, 0.14f, 0.46f);
                    deckColor = new Color(0.14f, 0.10f, 0.32f);
                    break;
                case "theme_halloween":
                    stageColor = new Color(0.88f, 0.42f, 0.12f);
                    deckColor = new Color(0.26f, 0.14f, 0.34f);
                    break;
                case "theme_vip":
                    stageColor = new Color(0.95f, 0.76f, 0.20f);
                    deckColor = new Color(0.72f, 0.56f, 0.16f);
                    break;
                case "theme_rainbow":
                    stageColor = Color.HSVToRGB(0.12f, 0.55f, 0.92f);
                    deckColor = Color.HSVToRGB(0.30f, 0.50f, 0.78f);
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

        private GameObject BuildRainbowTunnel(Transform parent)
        {
            var root = new GameObject("Decor_RainbowTunnel");
            root.transform.SetParent(parent, false);
            Color[] cols = { new Color(1f, 0.35f, 0.45f), new Color(1f, 0.72f, 0.22f), new Color(0.35f, 0.88f, 0.52f), new Color(0.35f, 0.72f, 1f), new Color(0.75f, 0.48f, 1f) };
            for (int i = 0; i < cols.Length; i++)
            {
                var mat = MakeMat(cols[i], 0.15f, 0.6f, cols[i] * 0.25f);
                var seg = MakePart(PrimitiveType.Cylinder, $"Seg_{i}", root.transform, new Vector3(0f, 0.26f, -0.32f + i * 0.16f), new Vector3(0.46f, 0.08f, 0.46f), mat);
                seg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            return root;
        }

        private GameObject BuildCarrotSlide(Transform parent)
        {
            var root = new GameObject("Decor_CarrotSlide");
            root.transform.SetParent(parent, false);
            var matOrange = MakeMat(new Color(0.98f, 0.46f, 0.12f), 0.1f, 0.45f);
            var matGreen = MakeMat(new Color(0.24f, 0.74f, 0.28f), 0.1f, 0.4f);
            MakePart(PrimitiveType.Cube, "Tower", root.transform, new Vector3(0f, 0.36f, 0.18f), new Vector3(0.36f, 0.72f, 0.30f), matOrange);
            var slide = MakePart(PrimitiveType.Cube, "Slide", root.transform, new Vector3(0f, 0.28f, -0.18f), new Vector3(0.28f, 0.08f, 0.66f), matOrange);
            slide.transform.localRotation = Quaternion.Euler(34f, 0f, 0f);
            MakePart(PrimitiveType.Sphere, "Leaf1", root.transform, new Vector3(-0.08f, 0.80f, 0.18f), new Vector3(0.16f, 0.24f, 0.16f), matGreen);
            MakePart(PrimitiveType.Sphere, "Leaf2", root.transform, new Vector3(0.08f, 0.82f, 0.18f), new Vector3(0.16f, 0.26f, 0.16f), matGreen);
            return root;
        }

        private GameObject BuildMusicBoxTower(Transform parent)
        {
            var root = new GameObject("Decor_MusicBoxTower");
            root.transform.SetParent(parent, false);
            var matPink = MakeMat(new Color(0.98f, 0.62f, 0.78f), 0.25f, 0.65f);
            var matGold = MakeMat(new Color(1f, 0.84f, 0.24f), 0.85f, 0.82f, new Color(0.5f, 0.35f, 0.05f));
            MakePart(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 0.24f, 0f), new Vector3(0.50f, 0.48f, 0.50f), matPink);
            MakePart(PrimitiveType.Cylinder, "Stage", root.transform, new Vector3(0f, 0.52f, 0f), new Vector3(0.42f, 0.06f, 0.42f), matGold);
            var note = MakePart(PrimitiveType.Sphere, "NoteGem", root.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.24f, 0.24f, 0.24f), matGold);
            _spinningTransforms.Add(note.transform);
            return root;
        }

        private GameObject BuildMiniFerrisWheel(Transform parent)
        {
            var root = new GameObject("Decor_MiniFerrisWheel");
            root.transform.SetParent(parent, false);
            var matFrame = MakeMat(new Color(0.98f, 0.94f, 0.86f), 0.4f, 0.7f);
            MakePart(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.46f, 0.10f, 0.60f), matFrame);
            MakePart(PrimitiveType.Cylinder, "Pillar", root.transform, new Vector3(-0.16f, 0.42f, 0f), new Vector3(0.08f, 0.38f, 0.08f), matFrame);

            var spinner = new GameObject("FerrisSpinner");
            spinner.transform.SetParent(root.transform, false);
            spinner.transform.localPosition = new Vector3(0.04f, 0.66f, 0f);
            _spinningTransforms.Add(spinner.transform);

            Color[] pods = { new Color(1f, 0.45f, 0.6f), new Color(1f, 0.82f, 0.25f), new Color(0.42f, 0.85f, 1f), new Color(0.55f, 0.92f, 0.52f), new Color(0.85f, 0.58f, 1f), new Color(1f, 0.62f, 0.30f) };
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                Vector3 pos = new Vector3(0f, Mathf.Cos(a) * 0.40f, Mathf.Sin(a) * 0.40f);
                var matPod = MakeMat(pods[i], 0.2f, 0.65f, pods[i] * 0.3f);
                MakePart(PrimitiveType.Cube, $"Pod_{i}", spinner.transform, pos, new Vector3(0.20f, 0.18f, 0.18f), matPod);
            }
            return root;
        }

        private GameObject BuildGiantSunflowerTower(Transform parent)
        {
            var root = BuildSunflowerPot(parent);
            root.name = "Decor_GiantSunflowerTower";
            root.transform.localScale = new Vector3(1.28f, 1.38f, 1.28f);
            return root;
        }

        private GameObject BuildCrystalCastle(Transform parent)
        {
            var root = new GameObject("Decor_CrystalCastle");
            root.transform.SetParent(parent, false);
            var matCrystal = MakeMat(new Color(0.58f, 0.92f, 1.0f), 0.85f, 0.94f, new Color(0.25f, 0.65f, 0.95f));
            var matGold = MakeMat(new Color(1f, 0.86f, 0.25f), 0.92f, 0.88f, new Color(0.6f, 0.45f, 0.08f));
            MakePart(PrimitiveType.Cube, "Keep", root.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.56f, 0.60f, 0.56f), matCrystal);
            MakePart(PrimitiveType.Cylinder, "SpireC", root.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.26f, 0.34f, 0.26f), matCrystal);
            MakePart(PrimitiveType.Sphere, "Crown", root.transform, new Vector3(0f, 1.16f, 0f), new Vector3(0.22f, 0.22f, 0.22f), matGold);
            MakePart(PrimitiveType.Cylinder, "TurretL", root.transform, new Vector3(-0.24f, 0.58f, 0.22f), new Vector3(0.14f, 0.28f, 0.14f), matGold);
            MakePart(PrimitiveType.Cylinder, "TurretR", root.transform, new Vector3(0.24f, 0.58f, -0.22f), new Vector3(0.14f, 0.28f, 0.14f), matGold);
            return root;
        }

        private GameObject BuildCakeStand(Transform parent)
        {
            var root = new GameObject("Decor_CakeStand");
            root.transform.SetParent(parent, false);
            var matPlate = MakeMat(new Color(1f, 0.98f, 0.94f), 0.3f, 0.7f);
            var matCake = MakeMat(new Color(1f, 0.92f, 0.80f), 0.05f, 0.35f);
            var matPink = MakeMat(new Color(1f, 0.55f, 0.72f), 0.1f, 0.5f);
            var matBerry = MakeMat(new Color(0.95f, 0.18f, 0.24f), 0.15f, 0.6f);
            MakePart(PrimitiveType.Cylinder, "Stand", root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.50f, 0.06f, 0.50f), matPlate);
            MakePart(PrimitiveType.Cylinder, "Tier1", root.transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.44f, 0.14f, 0.44f), matCake);
            MakePart(PrimitiveType.Cylinder, "Tier2", root.transform, new Vector3(0f, 0.46f, 0f), new Vector3(0.32f, 0.12f, 0.32f), matPink);
            MakePart(PrimitiveType.Sphere, "Berry", root.transform, new Vector3(0f, 0.64f, 0f), new Vector3(0.16f, 0.18f, 0.16f), matBerry);
            return root;
        }

        private GameObject BuildSunflowerCafe(Transform parent)
        {
            var root = BuildHamsterHouse(parent);
            root.name = "Decor_SunflowerCafe";
            var matAwning = MakeMat(new Color(1f, 0.82f, 0.18f), 0.15f, 0.45f, new Color(0.35f, 0.25f, 0.02f));
            var awning = MakePart(PrimitiveType.Cube, "CafeAwning", root.transform, new Vector3(0f, 0.46f, -0.34f), new Vector3(0.58f, 0.08f, 0.24f), matAwning);
            awning.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            return root;
        }

        private GameObject BuildCrownCushion(Transform parent)
        {
            var root = new GameObject("Decor_CrownCushion");
            root.transform.SetParent(parent, false);
            var matVelvet = MakeMat(new Color(0.76f, 0.14f, 0.28f), 0.15f, 0.45f);
            var matGold = MakeMat(new Color(1f, 0.84f, 0.20f), 0.92f, 0.88f, new Color(0.6f, 0.45f, 0.05f));
            MakePart(PrimitiveType.Sphere, "Cushion", root.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.62f, 0.28f, 0.62f), matVelvet);
            MakePart(PrimitiveType.Cylinder, "CrownBand", root.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.38f, 0.14f, 0.38f), matGold);
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f) * Mathf.PI * 2f;
                MakePart(PrimitiveType.Sphere, $"Gem_{i}", root.transform, new Vector3(Mathf.Cos(a) * 0.16f, 0.58f, Mathf.Sin(a) * 0.16f), Vector3.one * 0.10f, matGold);
            }
            return root;
        }

        private GameObject BuildCoinFountain(Transform parent)
        {
            var root = new GameObject("Decor_CoinFountain");
            root.transform.SetParent(parent, false);
            var matMarble = MakeMat(new Color(0.94f, 0.96f, 1f), 0.3f, 0.8f);
            var matGold = MakeMat(new Color(1f, 0.84f, 0.18f), 0.92f, 0.88f, new Color(0.7f, 0.55f, 0.1f));
            MakePart(PrimitiveType.Cylinder, "Basin", root.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.64f, 0.12f, 0.64f), matMarble);
            MakePart(PrimitiveType.Cylinder, "Pillar", root.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.18f, 0.30f, 0.18f), matMarble);
            MakePart(PrimitiveType.Cylinder, "TopBowl", root.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.40f, 0.08f, 0.40f), matMarble);
            var jet = MakePart(PrimitiveType.Sphere, "GoldJet", root.transform, new Vector3(0f, 0.90f, 0f), new Vector3(0.24f, 0.24f, 0.24f), matGold);
            _spinningTransforms.Add(jet.transform);
            return root;
        }

        private GameObject BuildLegendTrophy(Transform parent)
        {
            var root = new GameObject("Decor_LegendTrophy");
            root.transform.SetParent(parent, false);
            var matBase = MakeMat(new Color(0.25f, 0.14f, 0.08f), 0.2f, 0.5f);
            var matGold = MakeMat(new Color(1f, 0.86f, 0.22f), 0.95f, 0.92f, new Color(0.8f, 0.62f, 0.10f));
            MakePart(PrimitiveType.Cube, "Pedestal", root.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.44f, 0.28f, 0.44f), matBase);
            MakePart(PrimitiveType.Cylinder, "Stem", root.transform, new Vector3(0f, 0.40f, 0f), new Vector3(0.14f, 0.18f, 0.14f), matGold);
            MakePart(PrimitiveType.Cylinder, "Cup", root.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.42f, 0.22f, 0.42f), matGold);
            MakePart(PrimitiveType.Sphere, "Star", root.transform, new Vector3(0f, 0.98f, 0f), new Vector3(0.22f, 0.22f, 0.22f), matGold);
            return root;
        }

        private GameObject BuildGoldenPalace(Transform parent)
        {
            var root = BuildCrystalCastle(parent);
            root.name = "Decor_GoldenPalace";
            var matGold = MakeMat(new Color(1f, 0.84f, 0.18f), 0.95f, 0.92f, new Color(0.85f, 0.65f, 0.10f));
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>())
            {
                mr.sharedMaterial = matGold;
            }
            root.transform.localScale = new Vector3(1.12f, 1.18f, 1.12f);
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
