using System.Collections;
using HamsterPusher.Audio;
using HamsterPusher.Config;
using HamsterPusher.Core;
using HamsterPusher.Mechanics;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Lottery
{
    public class JpcRushController : MonoBehaviour
    {
        public enum RushPhase
        {
            Inactive,
            Intro,
            RoundDance,
            ContinueReveal,
            JpAwarded,
            FailSuspense,
            Revival,
            Outro
        }

        [Header("References")]
        [SerializeField] private JpcRushConfig config;
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private CoinPayoutShooter payoutShooter;
        [SerializeField] private HamsterActorBase hamsterActor;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Light mainDirectionalLight;
        [SerializeField] private Light[] jpcDiscoLights;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private ArcadeVfxManager vfxManager;

        public RushPhase CurrentPhase { get; private set; } = RushPhase.Inactive;
        public bool IsRushActive => CurrentPhase != RushPhase.Inactive;
        public int CurrentStreak { get; private set; }
        public int TotalRushPayout { get; private set; }
        public bool ProgressiveJpWonInThisRush { get; private set; }
        public string RushHeadline { get; private set; } = string.Empty;
        public string RushSubline { get; private set; } = string.Empty;

        private Vector3 _defaultCamPos;
        private Quaternion _defaultCamRot;
        private float _defaultLightIntensity = 1.25f;
        private bool _camCached;
        private float _cameraBlend;
        private float _targetCameraBlend;
        private bool _forceRevivalOnce;

        private void Awake()
        {
            if (hamsterActor == null)
            {
                hamsterActor = FindFirstObjectByType<HamsterActorBase>();
            }
            CacheStageDefaults();
            SetDiscoLightsActive(false);
        }

        private void CacheStageDefaults()
        {
            if (_camCached) return;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null)
            {
                _defaultCamPos = mainCamera.transform.position;
                _defaultCamRot = mainCamera.transform.rotation;
                _camCached = true;
            }
            if (mainDirectionalLight != null)
            {
                _defaultLightIntensity = mainDirectionalLight.intensity;
            }
        }

        private void Update()
        {
            if (_camCached && mainCamera != null && config != null)
            {
                _cameraBlend = Mathf.MoveTowards(_cameraBlend, _targetCameraBlend, Time.deltaTime * 2.2f);
                float smooth = Mathf.SmoothStep(0f, 1f, _cameraBlend);

                Vector3 targetPos = _defaultCamPos + config.jpcCameraOffset;
                Quaternion targetRot = _defaultCamRot * Quaternion.Euler(config.jpcCameraPitchOffset, 0f, 0f);
                mainCamera.transform.position = Vector3.Lerp(_defaultCamPos, targetPos, smooth);
                mainCamera.transform.rotation = Quaternion.Slerp(_defaultCamRot, targetRot, smooth);

                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.intensity = Mathf.Lerp(_defaultLightIntensity, config.darkenedLightIntensity, smooth);
                }
            }

            if (IsRushActive && jpcDiscoLights != null)
            {
                for (int i = 0; i < jpcDiscoLights.Length; i++)
                {
                    if (jpcDiscoLights[i] == null) continue;
                    float hue = ((Time.time * 0.65f) + i * 0.5f) % 1f;
                    jpcDiscoLights[i].color = Color.HSVToRGB(hue, 0.85f, 1f);
                }
            }
        }

        public void ArmGuaranteedRevivalForTest()
        {
            _forceRevivalOnce = true;
        }

        public Coroutine StartRush()
        {
            if (IsRushActive) return null;
            return StartCoroutine(RunHarvestRushSequence());
        }

        private IEnumerator RunHarvestRushSequence()
        {
            CacheStageDefaults();
            CurrentStreak = 0;
            TotalRushPayout = 0;
            ProgressiveJpWonInThisRush = false;

            sessionState?.NotifyJpcTriggered();

            // 1. Intro (Darken stage + Disco lights + Camera zoom)
            CurrentPhase = RushPhase.Intro;
            _targetCameraBlend = 1f;
            SetDiscoLightsActive(true);
            vfxManager?.SetJpcConfettiActive(true);
            vfxManager?.PlayStageBurst(45);
            RushHeadline = "ひまわりの種・収穫ラッシュ突入！";
            int jpTarget = config != null ? config.progressiveJpTargetStreak : 5;
            RushSubline = $"継続率 {(config != null ? Mathf.RoundToInt(config.continuationRate * 100f) : 80)}% / {jpTarget}連達成でプログレッシブJP！";

            if (hamsterActor != null)
            {
                hamsterActor.SetCostumeLevel(2);
                hamsterActor.SetState(HamsterActorState.PoseJpc);
            }

            yield return new WaitForSeconds(config != null ? config.introDuration : 1.6f);

            // 2. Continuation Loop
            bool keepGoing = true;
            while (keepGoing)
            {
                CurrentPhase = RushPhase.RoundDance;
                int nextRound = CurrentStreak + 1;
                RushHeadline = $"収穫ラッシュ {nextRound}ラウンド目！";
                RushSubline = BuildProgressSubline(jpTarget);

                if (hamsterActor != null)
                {
                    hamsterActor.SetCostumeLevel(2);
                    hamsterActor.SetState(HamsterActorState.Dancing);
                    hamsterActor.SetGoldMode(true);
                    hamsterActor.SetMirrorBallActive(true);
                    yield return WaitForVideoPrepare();
                }

                yield return new WaitForSeconds(config != null ? config.roundDanceDuration : 4.2f);

                float contRate = config != null ? config.continuationRate : 0.80f;
                bool continued = Random.value < contRate;

                if (continued)
                {
                    yield return HandleRoundSuccess(jpTarget);
                }
                else
                {
                    // Fail fakeout (転ぶ / 満腹で寝る)
                    CurrentPhase = RushPhase.FailSuspense;
                    RushHeadline = Random.value < 0.5f ? "おっと…転んでしまった！？" : "満腹でうとうと…終了か！？";
                    RushSubline = "まだ諦めるな…！";

                    if (hamsterActor != null)
                    {
                        hamsterActor.SetState(HamsterActorState.PoseMiss);
                        yield return WaitForVideoPrepare();
                    }
                    audioManager?.PlayMiss();

                    yield return new WaitForSeconds(config != null ? config.failSuspenseDuration : 2.8f);

                    float revRate = config != null ? config.revivalRate : 0.22f;
                    bool revived = _forceRevivalOnce || (Random.value < revRate);
                    _forceRevivalOnce = false;

                    if (revived)
                    {
                        CurrentPhase = RushPhase.Revival;
                        RushHeadline = "おかわり！！奇跡の復活！！";
                        RushSubline = "ハムスターが跳ね起きてラッシュ継続！";
                        audioManager?.PlayRevival();
                        vfxManager?.PlayStageBurst(50);
                        GameplayJuiceManager.Instance?.ShowBanner("★ おかわり復活！！ ★", "奇跡のラッシュ継続！！", BannerTheme.Revival, 2.3f);

                        if (hamsterActor != null)
                        {
                            hamsterActor.SetCostumeLevel(2);
                            hamsterActor.SetState(HamsterActorState.PoseBigWin);
                            hamsterActor.SetGoldMode(true);
                            hamsterActor.SetMirrorBallActive(true);
                            yield return WaitForVideoPrepare();
                        }

                        yield return new WaitForSeconds(config != null ? config.revivalDuration : 3.2f);
                        yield return HandleRoundSuccess(jpTarget);
                    }
                    else
                    {
                        keepGoing = false;
                    }
                }
            }

            // 3. Outro & Return to Normal Stage
            CurrentPhase = RushPhase.Outro;
            RushHeadline = $"収穫ラッシュ終了！ {CurrentStreak}連継続！";
            RushSubline = $"合計獲得: +{TotalRushPayout:N0} 枚" + (ProgressiveJpWonInThisRush ? " (JP獲得!!)" : "");

            yield return new WaitForSeconds(config != null ? config.outroDuration : 2.0f);

            _targetCameraBlend = 0f;
            SetDiscoLightsActive(false);
            vfxManager?.SetJpcConfettiActive(false);

            if (hamsterActor != null)
            {
                hamsterActor.SetState(HamsterActorState.Idle);
                hamsterActor.SetCostumeLevel(0);
            }

            RushHeadline = string.Empty;
            RushSubline = string.Empty;
            CurrentPhase = RushPhase.Inactive;
        }

        private IEnumerator HandleRoundSuccess(int jpTarget)
        {
            CurrentStreak++;
            sessionState?.RecordRushStreak(CurrentStreak);

            int roundPayout = config != null ? config.payoutPerRound : 50;
            TotalRushPayout += roundPayout;
            payoutShooter?.EnqueuePayout(roundPayout);

            CurrentPhase = RushPhase.ContinueReveal;
            RushHeadline = $"継続！ {CurrentStreak}連達成！ +{roundPayout}枚！";
            RushSubline = BuildProgressSubline(jpTarget);
            audioManager?.PlayRushContinue();
            vfxManager?.PlayStageBurst(28);
            GameplayJuiceManager.Instance?.ShowBanner($"★ {CurrentStreak}連継続！ +{roundPayout}枚！ ★", BuildProgressSubline(jpTarget), BannerTheme.Big, 2.0f);

            if (hamsterActor != null)
            {
                hamsterActor.SetState(HamsterActorState.PoseJpc);
                yield return WaitForVideoPrepare();
            }

            yield return new WaitForSeconds(config != null ? config.continueRevealDuration : 2.8f);

            // Check Progressive JP milestone (once per rush at target streak)
            if (!ProgressiveJpWonInThisRush && CurrentStreak >= jpTarget && sessionState != null)
            {
                ProgressiveJpWonInThisRush = true;
                int jpAmount = sessionState.ConsumeProgressiveJp();
                TotalRushPayout += jpAmount;

                CurrentPhase = RushPhase.JpAwarded;
                RushHeadline = $"PROGRESSIVE JP 獲得！！ +{jpAmount:N0}枚！！";
                RushSubline = $"{CurrentStreak}連達成ボーナス！さらにラッシュ継続！";
                audioManager?.PlayJpFanfare();
                vfxManager?.PlayStageBurst(80);
                GameplayJuiceManager.Instance?.ShowBanner($"★★ PROGRESSIVE JP +{jpAmount:N0}枚！！ ★★", $"{CurrentStreak}連達成！おめでとう！！", BannerTheme.Jpc, 3.6f);

                EnqueueJpPayout(jpAmount);

                if (hamsterActor != null)
                {
                    hamsterActor.SetState(HamsterActorState.PoseBigWin);
                    hamsterActor.SetGoldMode(true);
                    hamsterActor.SetMirrorBallActive(true);
                    yield return WaitForVideoPrepare();
                }

                yield return new WaitForSeconds(config != null ? config.jpCelebrationDuration : 5.0f);
            }
        }

        private IEnumerator WaitForVideoPrepare()
        {
            if (hamsterActor == null) yield break;
            float wait = 0f;
            while (hamsterActor.IsPreparingClip && wait < 1.0f)
            {
                wait += Time.deltaTime;
                yield return null;
            }
        }

        private void EnqueueJpPayout(int jpAmount)
        {
            if (payoutShooter == null || jpAmount <= 0) return;

            if (config != null && config.useHighValueCoinsForJpPayout && config.highValueCoinUnit >= 2)
            {
                int highCount = jpAmount / config.highValueCoinUnit;
                int remainder = jpAmount % config.highValueCoinUnit;
                payoutShooter.EnqueueHighValuePayout(highCount);
                if (remainder > 0) payoutShooter.EnqueuePayout(remainder);
            }
            else
            {
                payoutShooter.EnqueuePayout(jpAmount);
            }
        }

        private string BuildProgressSubline(int jpTarget)
        {
            if (ProgressiveJpWonInThisRush)
            {
                return $"累計獲得: +{TotalRushPayout:N0}枚（JP獲得済み！）";
            }

            int remain = Mathf.Max(0, jpTarget - CurrentStreak);
            return $"累計獲得: +{TotalRushPayout:N0}枚 / JP獲得まであと {remain}連！";
        }

        private void SetDiscoLightsActive(bool active)
        {
            if (jpcDiscoLights == null) return;
            for (int i = 0; i < jpcDiscoLights.Length; i++)
            {
                if (jpcDiscoLights[i] != null)
                {
                    jpcDiscoLights[i].enabled = active;
                }
            }
        }
    }
}
