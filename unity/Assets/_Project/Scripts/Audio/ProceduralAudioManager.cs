using UnityEngine;

namespace HamsterPusher.Audio
{
    /// <summary>
    /// 外部音声素材を使わず AudioClip.Create で効果音を合成するゼロ依存 SE マネージャー。
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        private const int SampleRate = 44100;

        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.55f;

        private AudioSource _sfxSource;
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

        private float _lastWinSoundTime;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            BuildAllClips();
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

        public void PlayCoinInsert() => PlayOneShot(_clipInsert, 0.35f, Random.Range(0.95f, 1.08f));

        public void PlayCoinWin()
        {
            // 大量落下時の耳障りな重なりを防ぐため短いレート制限を入れる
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
