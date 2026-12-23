using System.Collections;
using System.Collections.Generic;
using HamsterPusher.Audio;
using HamsterPusher.Config;
using HamsterPusher.Core;
using HamsterPusher.Lottery;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Mechanics
{
    /// <summary>
    /// フィールドボール（7個でJPC確定・サイド落ちロストなし）および
    /// コインタワー（10段＋頂上高額メダル）の生成・管理を行うギミックマネージャー。
    /// </summary>
    public class FieldGimmickManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FieldGimmickConfig config;
        [SerializeField] private FieldBallEntity ballPrefab;
        [SerializeField] private Transform ballContainer;
        [SerializeField] private CoinPool coinPool;
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private DanceLotteryController lotteryController;
        [SerializeField] private JpcRushController jpcRushController;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private ArcadeVfxManager vfxManager;

        [Header("Spawn Positions")]
        [SerializeField] private Vector3 ballDropOrigin = new Vector3(0f, 2.35f, 1.55f);
        [SerializeField] private float ballDropSpreadX = 1.25f;
        [SerializeField] private Vector3 towerSpawnOrigin = new Vector3(0f, 0.56f, 0.55f);
        [SerializeField] private float towerSpawnSpreadX = 1.15f;

        private readonly List<FieldBallEntity> _activeBalls = new List<FieldBallEntity>(8);
        private readonly Queue<FieldBallEntity> _ballPool = new Queue<FieldBallEntity>(8);
        private int _lastObservedInserts;
        private int _insertCounterForBall;

        public int ActiveBallCount => _activeBalls.Count;
        public int BallsRequiredForJpc => config != null ? config.ballsRequiredForJpc : 7;

        private void Awake()
        {
            if (ballContainer == null) ballContainer = transform;
            PrewarmBalls();
        }

        private void Start()
        {
            if (sessionState != null)
            {
                _lastObservedInserts = sessionState.TotalInsertedCoins;
                sessionState.OnStateChanged += OnSessionStateChanged;
            }

            int initialBalls = config != null ? config.initialFieldBalls : 1;
            for (int i = 0; i < initialBalls; i++)
            {
                TrySpawnBall();
            }
        }

        private void OnDestroy()
        {
            if (sessionState != null)
            {
                sessionState.OnStateChanged -= OnSessionStateChanged;
            }
        }

        private void PrewarmBalls()
        {
            if (ballPrefab == null) return;
            int max = config != null ? Mathf.Max(4, config.maxActiveBalls + 1) : 4;
            for (int i = 0; i < max; i++)
            {
                var ball = Instantiate(ballPrefab, ballContainer);
                ball.Deactivate();
                _ballPool.Enqueue(ball);
            }
        }

        private void OnSessionStateChanged()
        {
            if (sessionState == null || config == null) return;

            int delta = sessionState.TotalInsertedCoins - _lastObservedInserts;
            if (delta > 0)
            {
                _lastObservedInserts = sessionState.TotalInsertedCoins;
                _insertCounterForBall += delta;

                var shop = FindFirstObjectByType<CageShopManager>();
                float speedMult = (shop != null ? shop.BallSpawnSpeedMultiplier : 1f) * (sessionState.IsFeverActive ? 1.5f : 1f);
                int effectiveThreshold = Mathf.Max(6, Mathf.RoundToInt(config.insertsPerBallDrop / speedMult));

                if (_insertCounterForBall >= effectiveThreshold)
                {
                    _insertCounterForBall -= effectiveThreshold;
                    TrySpawnBall();
                }
            }
            else if (delta < 0)
            {
                // Save reset case
                _lastObservedInserts = sessionState.TotalInsertedCoins;
                _insertCounterForBall = 0;
            }
        }

        public bool TrySpawnBall()
        {
            if (ballPrefab == null) return false;
            int maxBalls = config != null ? config.maxActiveBalls : 3;
            if (_activeBalls.Count >= maxBalls) return false;

            FieldBallEntity ball = _ballPool.Count > 0 ? _ballPool.Dequeue() : Instantiate(ballPrefab, ballContainer);
            Vector3 pos = ballDropOrigin + new Vector3(
                Random.Range(-ballDropSpreadX, ballDropSpreadX),
                Random.Range(0f, 0.2f),
                Random.Range(-0.15f, 0.15f));
            Vector3 vel = new Vector3(Random.Range(-0.25f, 0.25f), -0.8f, -0.35f);

            ball.Activate(pos, vel);
            _activeBalls.Add(ball);
            return true;
        }

        public void HandleBallCollected(FieldBallEntity ball, bool isPlayerWin)
        {
            if (ball == null || !ball.IsActiveInField) return;

            if (!isPlayerWin)
            {
                // サイド落ちしたボールはロストさせずフィールド奥から再投入する
                bool shouldRespawn = config == null || config.respawnSideOutBall;
                if (shouldRespawn)
                {
                    Vector3 respawnPos = ballDropOrigin + new Vector3(
                        Random.Range(-ballDropSpreadX, ballDropSpreadX),
                        0.15f,
                        0f);
                    ball.Activate(respawnPos, new Vector3(0f, -0.6f, -0.3f));
                    return;
                }
            }

            // 手前獲得口へ落下 → プールへ返却＆ボール獲得処理
            ball.Deactivate();
            _activeBalls.Remove(ball);
            _ballPool.Enqueue(ball);

            if (!isPlayerWin || sessionState == null) return;

            int bonus = config != null ? config.ballDropBonusCoins : 30;
            if (bonus > 0)
            {
                sessionState.AddWonCoins(bonus);
            }

            audioManager?.PlayBigWin();
            vfxManager?.PlayStageBurst(36);
            GameplayJuiceManager.Instance?.TriggerCameraShake(0.11f, 0.22f);
            GameplayJuiceManager.Instance?.TriggerVibration(false);

            int required = BallsRequiredForJpc;
            int newCount = sessionState.AddCollectedBall(1);

            if (newCount >= required)
            {
                sessionState.ResetCollectedBalls();
                GameplayJuiceManager.Instance?.ShowBanner("★ ボール7個コンプリート！！ ★", "保留に関係なく即・収穫ラッシュ突入！！", BannerTheme.Jpc, 2.6f);
                TriggerGuaranteedJpcFromBalls();
            }
            else if (newCount == 3)
            {
                int milestoneBonus = 30;
                sessionState.AddWonCoins(milestoneBonus);
                SpawnCoinTower();
                GameplayJuiceManager.Instance?.ShowBanner("★ ボール3個達成！道中ボーナス！ ★", $"コインタワー出現 ＆ +{bonus + milestoneBonus}枚！", BannerTheme.Big, 2.2f);
            }
            else if (newCount == 5)
            {
                int milestoneBonus = 50;
                sessionState.AddWonCoins(milestoneBonus);
                SpawnCoinTower();
                TrySpawnBall();
                GameplayJuiceManager.Instance?.ShowBanner("★ ボール5個達成！あと2個でJPC！ ★", $"コインタワー＋追加ボール ＆ +{bonus + milestoneBonus}枚！", BannerTheme.Big, 2.2f);
            }
            else
            {
                GameplayJuiceManager.Instance?.ShowBanner($"ボール獲得！ ({newCount} / {required})", $"+{bonus}枚ボーナス！7個で即JPC！", BannerTheme.Medium, 1.8f);
            }

            // フィールドにボールが0個になったら1個補充して常に目標が見える状態を維持
            if (_activeBalls.Count == 0)
            {
                TrySpawnBall();
            }
        }

        private void TriggerGuaranteedJpcFromBalls()
        {
            audioManager?.PlayJpcStart();
            vfxManager?.PlayStageBurst(65);

            if (lotteryController != null)
            {
                lotteryController.InterruptForGuaranteedJpc();
            }
            else if (jpcRushController != null && !jpcRushController.IsRushActive)
            {
                jpcRushController.StartRush();
            }
        }

        public void SpawnCoinTower()
        {
            if (coinPool == null) return;
            StartCoroutine(SpawnCoinTowerRoutine());
        }

        public void OnDanceOutcomeRevealed(DanceOutcomeType outcome)
        {
            if (outcome == DanceOutcomeType.BigWin)
            {
                SpawnCoinTower();
                TrySpawnBall();
            }
            else if (outcome == DanceOutcomeType.MediumWin)
            {
                TrySpawnBall();
                var shop = FindFirstObjectByType<CageShopManager>();
                float shopBonus = shop != null ? shop.TowerChanceBonus : 0f;
                float chance = (config != null ? config.mediumWinTowerChance : 0.35f) + shopBonus;
                if (Random.value < chance)
                {
                    SpawnCoinTower();
                }
            }
        }

        private IEnumerator SpawnCoinTowerRoutine()
        {
            int layers = config != null ? config.towerNormalLayers : 10;
            float layerH = config != null ? config.towerLayerHeight : 0.063f;
            bool topHigh = config == null || config.placeHighValueCoinOnTop;

            Vector3 basePos = towerSpawnOrigin + new Vector3(
                Random.Range(-towerSpawnSpreadX, towerSpawnSpreadX),
                0f,
                Random.Range(-0.18f, 0.18f));

            var spawned = new List<CoinEntity>(layers + 1);

            for (int i = 0; i < layers; i++)
            {
                Vector3 pos = basePos + new Vector3(
                    Random.Range(-0.008f, 0.008f),
                    i * layerH,
                    Random.Range(-0.008f, 0.008f));
                var coin = coinPool.SpawnCoin(pos, Quaternion.Euler(0f, i * 18f, 0f), Vector3.zero, Vector3.zero, isHighValue: false, startContinuous: false);
                if (coin != null && coin.Body != null)
                {
                    coin.Body.linearDamping = 2.8f;
                    coin.Body.angularDamping = 3.5f;
                    spawned.Add(coin);
                }
            }

            if (topHigh)
            {
                Vector3 topPos = basePos + new Vector3(0f, layers * layerH + 0.01f, 0f);
                var topCoin = coinPool.SpawnCoin(topPos, Quaternion.identity, Vector3.zero, Vector3.zero, isHighValue: true, startContinuous: false);
                if (topCoin != null && topCoin.Body != null)
                {
                    topCoin.Body.linearDamping = 2.8f;
                    topCoin.Body.angularDamping = 3.5f;
                    spawned.Add(topCoin);
                }
            }

            audioManager?.PlayMediumWin();
            vfxManager?.PlayStageBurst(28);

            // 0.45秒だけ減衰を強めて綺麗に自立させた後、通常物理へ戻してプッシャーで豪快に崩れるようにする
            yield return new WaitForSeconds(0.45f);

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null && spawned[i].IsActiveInField && spawned[i].Body != null)
                {
                    spawned[i].Body.linearDamping = 0.05f;
                    spawned[i].Body.angularDamping = 0.25f;
                }
            }
        }
    }
}
