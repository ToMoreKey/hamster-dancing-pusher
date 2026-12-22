using HamsterPusher.Lottery;
using HamsterPusher.UI;
using UnityEngine;

namespace HamsterPusher.Audio
{
    public enum BgmMode
    {
        None,
        Title,
        Gameplay,
        Dance,
        JpcRush
    }

    /// <summary>
    /// 外部音声素材を使わず AudioClip.Create で効果音(SE)とシーン連動BGMを合成するゼロ依存オーディオマネージャー。
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        private const int SampleRate = 44100;

        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.24f;

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;

        private AudioClip _clipInsert;
        private AudioClip _clipWin;
        private AudioClip _clipChucker;
        private AudioClip _clipMiss;
        private AudioClip _clipSmallWin;
        private AudioClip _clipMediumWin;
        private AudioClip _clipBigWin;
        private AudioClip _clipJpcStart;
        private AudioClip _clipRushContinue;
        private AudioClip _clipRevival;
        private AudioClip _clipJpFanfare;
        private AudioClip _clipSeedUpgrade;
        private AudioClip _clipMissionComplete;

        private AudioClip _bgmTitle;
        private AudioClip _bgmGameplay;
        private AudioClip _bgmDance;
        private AudioClip _bgmJpcRush;

        private BgmMode _currentBgmMode = BgmMode.None;
        private float _lastWinSoundTime;
        private DanceLotteryController _cachedLottery;
        private JpcRushController _cachedJpc;

        public bool IsMuted { get; private set; }
        public bool IsBgmMuted { get; private set; }

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = bgmVolume;

            BuildAllClips();
            BuildAllBgmClips();
        }

        private void Start()
        {
            _cachedLottery = FindFirstObjectByType<DanceLotteryController>();
            _cachedJpc = FindFirstObjectByType<JpcRushController>();
            UpdateSceneBgm();
        }

        private void Update()
        {
            UpdateSceneBgm();
        }

        private void UpdateSceneBgm()
        {
            if (_bgmSource == null) return;

            BgmMode desired;
            if (TitleScreenController.IsTitleScreenOpen)
            {
                desired = BgmMode.Title;
            }
            else if (_cachedJpc != null && _cachedJpc.IsRushActive)
            {
                desired = BgmMode.JpcRush;
            }
            else if (_cachedLottery != null && _cachedLottery.IsDancing)
            {
                desired = BgmMode.Dance;
            }
            else
            {
                desired = BgmMode.Gameplay;
            }

            if (desired != _currentBgmMode)
            {
                SwitchBgm(desired);
            }

            float targetVol = IsBgmMuted ? 0f : bgmVolume;
            _bgmSource.volume = Mathf.MoveTowards(_bgmSource.volume, targetVol, Time.unscaledDeltaTime * 1.2f);
        }

        private void SwitchBgm(BgmMode mode)
        {
            _currentBgmMode = mode;
            AudioClip clip = mode switch
            {
                BgmMode.Title => _bgmTitle,
                BgmMode.Gameplay => _bgmGameplay,
                BgmMode.Dance => _bgmDance,
                BgmMode.JpcRush => _bgmJpcRush,
                _ => null
            };

            if (clip == null)
            {
                _bgmSource.Stop();
                return;
            }

            if (_bgmSource.clip != clip)
            {
                _bgmSource.clip = clip;
                _bgmSource.Play();
            }
            else if (!_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
        }

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (_sfxSource != null)
            {
                _sfxSource.mute = muted;
            }
        }

        public void ToggleMute()
        {
            SetMuted(!IsMuted);
        }

        public void SetBgmMuted(bool muted)
        {
            IsBgmMuted = muted;
            if (_bgmSource != null)
            {
                _bgmSource.mute = muted;
            }
        }

        public void ToggleBgmMute()
        {
            SetBgmMuted(!IsBgmMuted);
        }

        public void PlayCoinInsert() => PlayOneShot(_clipInsert, 0.35f, Random.Range(0.95f, 1.08f));

        public void PlayCoinWin()
        {
            if (Time.unscaledTime - _lastWinSoundTime < 0.055f) return;
            _lastWinSoundTime = Time.unscaledTime;
            PlayOneShot(_clipWin, 0.42f, Random.Range(0.96f, 1.12f));
        }

        public void PlayChuckerHit() => PlayOneShot(_clipChucker, 0.55f, 1.0f);
        public void PlayMiss() => PlayOneShot(_clipMiss, 0.45f, 1.0f);
        public void PlaySmallWin() => PlayOneShot(_clipSmallWin, 0.60f, 1.0f);
        public void PlayMediumWin() => PlayOneShot(_clipMediumWin, 0.68f, 1.0f);
        public void PlayBigWin() => PlayOneShot(_clipBigWin, 0.80f, 1.0f);
        public void PlayJpcStart() => PlayOneShot(_clipJpcStart, 0.85f, 1.0f);
        public void PlayRushContinue() => PlayOneShot(_clipRushContinue, 0.72f, 1.0f);
        public void PlayRevival() => PlayOneShot(_clipRevival, 0.85f, 1.0f);
        public void PlayJpFanfare() => PlayOneShot(_clipJpFanfare, 0.95f, 1.0f);
        public void PlaySeedUpgrade() => PlayOneShot(_clipSeedUpgrade, 0.78f, 1.0f);
        public void PlayMissionComplete() => PlayOneShot(_clipMissionComplete, 0.82f, 1.0f);

        private void PlayOneShot(AudioClip clip, float volumeScale, float pitch)
        {
            if (IsMuted || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, masterVolume * volumeScale);
        }

        private void BuildAllClips()
        {
            _clipInsert = CreateMetallicPing("SE_Insert", 1480f, 2240f, 0.065f);
            _clipWin = CreateMetallicPing("SE_Win", 1980f, 2960f, 0.09f);
            _clipChucker = CreateArpeggio("SE_Chucker", new[] { 659.25f, 880f, 1174.66f }, 0.06f);
            _clipMiss = CreateSlide("SE_Miss", 340f, 165f, 0.28f);
            _clipSmallWin = CreateArpeggio("SE_SmallWin", new[] { 523.25f, 659.25f, 783.99f }, 0.075f);
            _clipMediumWin = CreateArpeggio("SE_MediumWin", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.08f);
            _clipBigWin = CreateArpeggio("SE_BigWin", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1567.98f }, 0.085f);
            _clipJpcStart = CreateArpeggio("SE_JpcStart", new[] { 440f, 554.37f, 659.25f, 880f, 1108.73f, 1318.5f }, 0.095f);
            _clipRushContinue = CreateArpeggio("SE_RushContinue", new[] { 783.99f, 987.77f, 1174.66f, 1567.98f }, 0.07f);
            _clipRevival = CreateArpeggio("SE_Revival", new[] { 392f, 523.25f, 659.25f, 783.99f, 1046.5f, 1567.98f }, 0.08f);
            _clipJpFanfare = CreateArpeggio("SE_JpFanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f, 1318.5f, 1567.98f }, 0.11f);
            _clipSeedUpgrade = CreateArpeggio("SE_SeedUpgrade", new[] { 587.33f, 783.99f, 1046.5f, 1396.91f, 1760f }, 0.055f);
            _clipMissionComplete = CreateArpeggio("SE_MissionComplete", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.075f);
        }

        private void BuildAllBgmClips()
        {
            // 1. Title: gentle music-box sunflower melody (C major)
            _bgmTitle = CreateMelodyLoop("BGM_Title", 112f,
                new[] { 523.25f, 659.25f, 783.99f, 659.25f, 880.00f, 783.99f, 659.25f, 587.33f,
                        523.25f, 659.25f, 783.99f, 1046.5f, 880.00f, 783.99f, 659.25f, 0f },
                new[] { 261.63f, 261.63f, 220.00f, 220.00f, 174.61f, 174.61f, 196.00f, 196.00f,
                        261.63f, 261.63f, 220.00f, 220.00f, 174.61f, 196.00f, 261.63f, 196.00f },
                false);

            // 2. Gameplay: cheerful casual arcade pop march
            _bgmGameplay = CreateMelodyLoop("BGM_Gameplay", 128f,
                new[] { 523.25f, 0f, 659.25f, 783.99f, 880.00f, 783.99f, 659.25f, 523.25f,
                        587.33f, 659.25f, 783.99f, 0f, 659.25f, 587.33f, 523.25f, 0f,
                        698.46f, 880.00f, 783.99f, 659.25f, 587.33f, 659.25f, 783.99f, 880.00f,
                        1046.5f, 880.00f, 783.99f, 659.25f, 587.33f, 783.99f, 523.25f, 0f },
                new[] { 261.63f, 196.00f, 261.63f, 196.00f, 220.00f, 164.81f, 220.00f, 164.81f,
                        174.61f, 130.81f, 196.00f, 146.83f, 261.63f, 196.00f, 261.63f, 196.00f,
                        174.61f, 220.00f, 261.63f, 196.00f, 146.83f, 196.00f, 220.00f, 246.94f,
                        261.63f, 220.00f, 174.61f, 196.00f, 196.00f, 146.83f, 261.63f, 196.00f },
                true);

            // 3. Dance: bouncy excited beat
            _bgmDance = CreateMelodyLoop("BGM_Dance", 146f,
                new[] { 587.33f, 698.46f, 880.00f, 698.46f, 1046.5f, 880.00f, 783.99f, 698.46f,
                        659.25f, 783.99f, 987.77f, 783.99f, 1174.66f, 1046.5f, 880.00f, 783.99f },
                new[] { 293.66f, 220.00f, 293.66f, 220.00f, 261.63f, 196.00f, 261.63f, 196.00f,
                        246.94f, 196.00f, 246.94f, 196.00f, 220.00f, 261.63f, 293.66f, 220.00f },
                true);

            // 4. JPC Rush: high-energy sunflower fever!
            _bgmJpcRush = CreateMelodyLoop("BGM_JpcRush", 164f,
                new[] { 659.25f, 783.99f, 1046.5f, 1318.5f, 1174.66f, 1046.5f, 880.00f, 1046.5f,
                        783.99f, 987.77f, 1174.66f, 1567.98f, 1318.5f, 1174.66f, 1046.5f, 1318.5f },
                new[] { 261.63f, 329.63f, 392.00f, 329.63f, 220.00f, 261.63f, 329.63f, 261.63f,
                        196.00f, 246.94f, 293.66f, 246.94f, 261.63f, 329.63f, 392.00f, 523.25f },
                true);
        }

        private static AudioClip CreateMelodyLoop(string clipName, float bpm, float[] melody, float[] bass, bool withPulsePerc)
        {
            float stepSec = 60f / bpm * 0.5f; // 8th notes
            int stepSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * stepSec));
            int totalSamples = stepSamples * melody.Length;
            var data = new float[totalSamples];

            for (int step = 0; step < melody.Length; step++)
            {
                float mFreq = melody[step];
                float bFreq = bass[step % bass.Length];
                int offset = step * stepSamples;
                bool isKick = withPulsePerc && (step % 2 == 0);

                for (int i = 0; i < stepSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float localNorm = i / (float)stepSamples;
                    float sample = 0f;

                    if (mFreq > 1f)
                    {
                        float mEnv = Mathf.Sin(Mathf.Min(1f, localNorm * 10f) * Mathf.PI * 0.5f) * Mathf.Exp(-localNorm * 2.4f);
                        float mWave = Mathf.Sin(2f * Mathf.PI * mFreq * t) * 0.72f
                                    + Mathf.Sin(2f * Mathf.PI * mFreq * 2f * t) * 0.20f
                                    + Mathf.Sin(2f * Mathf.PI * mFreq * 3f * t) * 0.08f;
                        sample += mWave * mEnv * 0.42f;
                    }

                    if (bFreq > 1f)
                    {
                        float bEnv = Mathf.Exp(-localNorm * 1.8f);
                        float bWave = Mathf.Sin(2f * Mathf.PI * bFreq * t);
                        sample += bWave * bEnv * 0.28f;
                    }

                    if (isKick && localNorm < 0.22f)
                    {
                        float kNorm = localNorm / 0.22f;
                        float kFreq = Mathf.Lerp(130f, 48f, kNorm);
                        float kEnv = (1f - kNorm) * (1f - kNorm);
                        sample += Mathf.Sin(2f * Mathf.PI * kFreq * t) * kEnv * 0.22f;
                    }

                    data[offset + i] = Mathf.Clamp(sample, -0.92f, 0.92f);
                }
            }

            return MakeClip(clipName, data);
        }

        private static AudioClip CreateMetallicPing(string clipName, float freqA, float freqB, float duration)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 38f);
                float wave = Mathf.Sin(2f * Mathf.PI * freqA * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * freqB * t) * 0.35f;
                data[i] = wave * env;
            }
            return MakeClip(clipName, data);
        }

        private static AudioClip CreateSlide(string clipName, float startFreq, float endFreq, float duration)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float norm = i / (float)samples;
                float freq = Mathf.Lerp(startFreq, endFreq, norm);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = 1f - norm;
                data[i] = Mathf.Sin(phase) * env * 0.6f;
            }
            return MakeClip(clipName, data);
        }

        private static AudioClip CreateArpeggio(string clipName, float[] notes, float noteDuration)
        {
            int noteSamples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteDuration));
            int totalSamples = noteSamples * notes.Length;
            var data = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                int offset = n * noteSamples;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float localNorm = i / (float)noteSamples;
                    float env = Mathf.Sin(Mathf.Min(1f, localNorm * 8f) * Mathf.PI * 0.5f) * Mathf.Exp(-localNorm * 2.8f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f
                               + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f;
                    data[offset + i] = wave * env * 0.7f;
                }
            }

            return MakeClip(clipName, data);
        }

        private static AudioClip MakeClip(string clipName, float[] samples)
        {
            var clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
