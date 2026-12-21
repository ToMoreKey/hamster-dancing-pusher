using System.Collections;
using HamsterPusher.Audio;
using HamsterPusher.Config;
using HamsterPusher.Core;
using HamsterPusher.Mechanics;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Lottery
{
    public class DanceLotteryController : MonoBehaviour
    {
        public enum LotteryPhase
        {
            Idle,
            Dancing,
            PoseReveal,
            Cooldown
        }

        [Header("References")]
        [SerializeField] private DanceLotteryConfig config;
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private CoinPayoutShooter payoutShooter;
        [SerializeField] private HamsterActorBase hamsterActor;
        [SerializeField] private JpcRushController jpcRushController;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private ArcadeVfxManager vfxManager;
        [SerializeField] private FieldGimmickManager gimmickManager;

        public LotteryPhase CurrentPhase { get; private set; } = LotteryPhase.Idle;
        public LotteryTicket? CurrentTicket { get; private set; }
        public string LastResultBanner { get; private set; } = "待機中（チャッカー通過でダンス開始）";

        private Coroutine _activeRoutine;

        private void Awake()
        {
            if (hamsterActor == null)
            {
                hamsterActor = FindFirstObjectByType<HamsterActorBase>();
            }
        }

        private void Update()
        {
            if (CurrentPhase != LotteryPhase.Idle || sessionState == null) return;
            if (jpcRushController != null && jpcRushController.IsRushActive) return;

            if (sessionState.TryDequeueLotteryTicket(out var nextTicket))
            {
                _activeRoutine = StartCoroutine(RunDanceSequence(nextTicket));
            }
        }

        public void EnqueueRandomDebugTicket()
        {
            if (sessionState == null || config == null) return;
            var ticket = config.RollTicket();
            sessionState.TryEnqueueLotteryTicket(ticket, countAsChuckerHit: false);
        }

        public void EnqueueDebugTicket(DanceOutcomeType forcedOutcome)
        {
            if (sessionState == null || config == null) return;
            var ticket = config.CreateTicket(forcedOutcome);
            sessionState.TryEnqueueLotteryTicket(ticket, countAsChuckerHit: false);
        }

        private IEnumerator RunDanceSequence(LotteryTicket ticket)
        {
            CurrentTicket = ticket;
            CurrentPhase = LotteryPhase.Dancing;
            LastResultBanner = "ハムスターダンス中...♪";

            float danceDuration = GetDanceDuration(ticket.Outcome);
            float poseDuration = GetPoseDuration(ticket.Outcome);

            if (hamsterActor != null)
            {
                hamsterActor.SetCostumeLevel(0);
                hamsterActor.SetState(HamsterActorState.Dancing);

                // 動画のPrepareラグでダンス表示時間が削られないよう最大1.0秒まで準備完了を待つ
                float prepWait = 0f;
                while (hamsterActor.IsPreparingClip && prepWait < 1.0f)
                {
                    prepWait += Time.deltaTime;
                    yield return null;
                }
            }

            // ステップアップ衣装予告（ダンス前半でサングラス、後半で王冠）
            if (ticket.CostumeLevel >= 1)
            {
                yield return new WaitForSeconds(danceDuration * 0.45f);
                if (hamsterActor != null) hamsterActor.SetCostumeLevel(1);

                if (ticket.CostumeLevel >= 2)
                {
                    yield return new WaitForSeconds(danceDuration * 0.30f);
                    if (hamsterActor != null) hamsterActor.SetCostumeLevel(2);
                    yield return new WaitForSeconds(danceDuration * 0.25f);
                }
                else
                {
                    yield return new WaitForSeconds(danceDuration * 0.55f);
                }
            }
            else
            {
                yield return new WaitForSeconds(danceDuration);
            }

            // 決めポーズ＆払い出し
            CurrentPhase = LotteryPhase.PoseReveal;
            LastResultBanner = ticket.PoseLabel;

            if (hamsterActor != null)
            {
                hamsterActor.SetState(MapOutcomeToActorState(ticket.Outcome));
            }

            PlayOutcomeSfx(ticket.Outcome);
            gimmickManager?.OnDanceOutcomeRevealed(ticket.Outcome);

            if (ticket.Outcome == DanceOutcomeType.JpcTrigger && jpcRushController != null)
            {
                LastResultBanner = "黄金の決めポーズ！JPC突入！";
                yield return new WaitForSeconds(poseDuration * 0.7f);

                // Launch Harvest Rush and wait until it completes
                Coroutine rushRoutine = jpcRushController.StartRush();
                if (rushRoutine != null)
                {
                    yield return rushRoutine;
                }

                LastResultBanner = $"収穫ラッシュ完了 (+{jpcRushController.TotalRushPayout:N0}枚)";
            }
            else
            {
                if (ticket.PayoutCoins > 0 && payoutShooter != null)
                {
                    payoutShooter.EnqueuePayout(ticket.PayoutCoins);
                }

                // 動画アクターが非ループ決めポーズ動画を再生中の場合は、動画終了（または上限秒数）までしっかり見せる
                if (hamsterActor != null && hamsterActor.IsPlayingOneShotClip)
                {
                    float maxWait = GetMaxVideoPoseWait(ticket.Outcome);
                    float elapsed = 0f;
                    while (!hamsterActor.HasOneShotClipFinished && elapsed < maxWait)
                    {
                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                }
                else
                {
                    yield return new WaitForSeconds(poseDuration);
                }
            }

            // クールダウン
            CurrentPhase = LotteryPhase.Cooldown;
            if (hamsterActor != null)
            {
                hamsterActor.SetState(HamsterActorState.Idle);
                hamsterActor.SetCostumeLevel(0);
            }

            sessionState?.NotifyDanceCompleted();
            float delay = config != null ? config.betweenLotteryDelay : 0.35f;
            yield return new WaitForSeconds(delay);

            CurrentTicket = null;
            CurrentPhase = LotteryPhase.Idle;
            _activeRoutine = null;
        }

        private float GetDanceDuration(DanceOutcomeType outcome)
        {
            if (config == null) return 1.2f;
            return outcome switch
            {
                DanceOutcomeType.Miss => config.missDanceDuration,
                DanceOutcomeType.BigWin or DanceOutcomeType.JpcTrigger => config.bigDanceDuration,
                _ => config.winDanceDuration
            };
        }

        private float GetPoseDuration(DanceOutcomeType outcome)
        {
            if (config == null) return 1.8f;
            return outcome switch
            {
                DanceOutcomeType.Miss => config.missPoseDuration,
                DanceOutcomeType.BigWin or DanceOutcomeType.JpcTrigger => config.bigPoseDuration,
                _ => config.winPoseDuration
            };
        }

        private float GetMaxVideoPoseWait(DanceOutcomeType outcome)
        {
            if (config == null) return 8.0f;
            return outcome switch
            {
                DanceOutcomeType.Miss => config.missVideoMaxWait > 0.5f ? config.missVideoMaxWait : 4.2f,
                DanceOutcomeType.BigWin or DanceOutcomeType.JpcTrigger => config.bigVideoMaxWait > 0.5f ? config.bigVideoMaxWait : 10.5f,
                _ => config.mediumVideoMaxWait > 0.5f ? config.mediumVideoMaxWait : 6.5f
            };
        }

        private void PlayOutcomeSfx(DanceOutcomeType outcome)
        {
            if (audioManager == null) return;
            switch (outcome)
            {
                case DanceOutcomeType.Miss: audioManager.PlayMiss(); break;
                case DanceOutcomeType.SmallWin: audioManager.PlaySmallWin(); break;
                case DanceOutcomeType.MediumWin:
                    audioManager.PlayMediumWin();
                    vfxManager?.PlayStageBurst(24);
                    break;
                case DanceOutcomeType.BigWin:
                    audioManager.PlayBigWin();
                    vfxManager?.PlayStageBurst(45);
                    break;
                case DanceOutcomeType.JpcTrigger:
                    audioManager.PlayJpcStart();
                    vfxManager?.PlayStageBurst(55);
                    break;
            }
        }

        private static HamsterActorState MapOutcomeToActorState(DanceOutcomeType outcome)
        {
            return outcome switch
            {
                DanceOutcomeType.Miss => HamsterActorState.PoseMiss,
                DanceOutcomeType.SmallWin => HamsterActorState.PoseSmallWin,
                DanceOutcomeType.MediumWin => HamsterActorState.PoseMediumWin,
                DanceOutcomeType.BigWin => HamsterActorState.PoseBigWin,
                DanceOutcomeType.JpcTrigger => HamsterActorState.PoseJpc,
                _ => HamsterActorState.Idle
            };
        }
    }
}
