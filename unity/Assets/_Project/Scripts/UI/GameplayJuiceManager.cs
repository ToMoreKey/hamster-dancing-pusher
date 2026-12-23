using System.Collections.Generic;
using HamsterPusher.Lottery;
using UnityEngine;

namespace HamsterPusher.UI
{
    public enum BannerTheme
    {
        Medium,
        Big,
        Jpc,
        Revival,
        Upgrade,
        Mission
    }

    /// <summary>
    /// 獲得コインのフローティング数値・COMBO表示・大型カットインバナー・
    /// 払い出しカウントアップ・カメラシェイク・スマホ振動を一元管理する演出マネージャー。
    /// </summary>
    public class GameplayJuiceManager : MonoBehaviour
    {
        private const float VirtualHeight = 720f;
        private const int MaxPopups = 32;

        public static GameplayJuiceManager Instance { get; private set; }

        [SerializeField] private Camera targetCamera;

        private JpcRushController _cachedJpc;

        public bool VibrationEnabled { get; private set; } = true;

        private struct CoinPopup
        {
            public float GuiX;
            public float GuiY;
            public float Age;
            public float Duration;
            public int Value;
            public string Text;
            public Color Tint;
        }

        private readonly List<CoinPopup> _popups = new List<CoinPopup>(MaxPopups);

        private struct TapRipple
        {
            public float GuiX;
            public float GuiY;
            public float Age;
            public float Duration;
        }

        private readonly List<TapRipple> _ripples = new List<TapRipple>(16);
        private Texture2D _rippleTex;

        // Combo tracking
        private int _comboCount;
        private float _comboTimer;
        private float _comboPopScale;

        // Center Cut-in Banner
        private string _bannerTitle;
        private string _bannerSub;
        private BannerTheme _bannerTheme;
        private float _bannerTimer;
        private float _bannerDuration;

        // Payout fast count-up overlay
        private int _payoutTarget;
        private float _payoutDisplay;
        private float _payoutHideTimer;

        // Camera shake (safe additive offset restored every frame)
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;
        private Vector3 _appliedShakeOffset;
        private float _lastVibrationTime;

        // Styles & procedural textures
        private Texture2D _bannerTex;
        private Texture2D _comboTex;
        private Texture2D _payoutTex;
        private GUIStyle _popupStyle;
        private GUIStyle _popupShadowStyle;
        private GUIStyle _comboStyle;
        private GUIStyle _bannerTitleStyle;
        private GUIStyle _bannerTitleShadowStyle;
        private GUIStyle _bannerSubStyle;
        private GUIStyle _payoutStyle;
        private bool _stylesReady;

        private void Awake()
        {
            Instance = this;
            if (targetCamera == null) targetCamera = Camera.main;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            RestoreCameraShake();
            if (_bannerTex != null) Destroy(_bannerTex);
            if (_comboTex != null) Destroy(_comboTex);
            if (_payoutTex != null) Destroy(_payoutTex);
            if (_rippleTex != null) Destroy(_rippleTex);
        }

        public void SpawnTapRipple(Vector2 screenPos)
        {
            if (TitleScreenController.IsTitleScreenOpen) return;
            float uiScale = Screen.height / VirtualHeight;
            if (_ripples.Count >= 16) _ripples.RemoveAt(0);
            _ripples.Add(new TapRipple
            {
                GuiX = screenPos.x / uiScale,
                GuiY = (Screen.height - screenPos.y) / uiScale,
                Age = 0f,
                Duration = 0.36f
            });
        }

        public void SetVibrationEnabled(bool enabled)
        {
            VibrationEnabled = enabled;
        }

        public void ToggleVibration()
        {
            VibrationEnabled = !VibrationEnabled;
        }

        public void NotifyCoinWon(Vector3 worldPos, int value)
        {
            if (TitleScreenController.IsTitleScreenOpen) return;

            // Update combo
            _comboCount += 1;
            _comboTimer = 1.45f;
            _comboPopScale = 1.35f;

            // Project world position to virtual GUI coordinates
            float uiScale = Screen.height / VirtualHeight;
            float vw = Screen.width / uiScale;
            float gx = vw * 0.5f + Random.Range(-110f, 110f);
            float gy = VirtualHeight * 0.78f;

            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null)
            {
                Vector3 sp = targetCamera.WorldToScreenPoint(worldPos);
                if (sp.z > 0f)
                {
                    gx = sp.x / uiScale + Random.Range(-16f, 16f);
                    gy = (Screen.height - sp.y) / uiScale - 14f;
                }
            }

            if (_popups.Count >= MaxPopups)
            {
                _popups.RemoveAt(0);
            }

            bool isBigCoin = value >= 5;
            _popups.Add(new CoinPopup
            {
                GuiX = gx,
                GuiY = gy,
                Age = 0f,
                Duration = isBigCoin ? 1.25f : 0.85f,
                Value = value,
                Text = isBigCoin ? $"+{value}!!" : $"+{value}",
                Tint = isBigCoin ? new Color(1.0f, 0.42f, 0.78f) : new Color(1.0f, 0.90f, 0.25f)
            });

            if (isBigCoin)
            {
                TriggerCameraShake(0.10f, 0.22f);
                TriggerVibration(false);
            }
        }

        public void AddPayoutCountup(int amount)
        {
            if (amount <= 0) return;
            if (_payoutHideTimer <= 0f)
            {
                _payoutTarget = amount;
                _payoutDisplay = 0f;
            }
            else
            {
                _payoutTarget += amount;
            }
            _payoutHideTimer = 3.2f;
        }

        public void ShowBanner(string title, string subtitle, BannerTheme theme, float duration = 2.2f)
        {
            _bannerTitle = title;
            _bannerSub = subtitle;
            _bannerTheme = theme;
            _bannerDuration = Mathf.Max(0.8f, duration);
            _bannerTimer = _bannerDuration;

            if (theme == BannerTheme.Big || theme == BannerTheme.Jpc || theme == BannerTheme.Revival)
            {
                TriggerCameraShake(theme == BannerTheme.Jpc ? 0.20f : 0.14f, 0.35f);
                TriggerVibration(true);
            }
            else if (theme == BannerTheme.Upgrade || theme == BannerTheme.Medium)
            {
                TriggerCameraShake(0.08f, 0.18f);
                TriggerVibration(false);
            }
        }

        public void TriggerCameraShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = Mathf.Max(_shakeDuration, duration);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void TriggerVibration(bool strong)
        {
            if (!VibrationEnabled) return;
            float cooldown = strong ? 0.25f : 0.45f;
            if (Time.unscaledTime - _lastVibrationTime < cooldown) return;
            _lastVibrationTime = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void Update()
        {
            RestoreCameraShake();

            float dt = Time.unscaledDeltaTime;

            // Update floating coin popups
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                p.Age += dt;
                if (p.Age >= p.Duration)
                {
                    _popups.RemoveAt(i);
                }
                else
                {
                    _popups[i] = p;
                }
            }

            // Update tap ripples
            for (int i = _ripples.Count - 1; i >= 0; i--)
            {
                var r = _ripples[i];
                r.Age += dt;
                if (r.Age >= r.Duration) _ripples.RemoveAt(i);
                else _ripples[i] = r;
            }

            // Update combo
            if (_comboTimer > 0f)
            {
                _comboTimer -= dt;
                _comboPopScale = Mathf.MoveTowards(_comboPopScale, 1f, dt * 2.5f);
                if (_comboTimer <= 0f)
                {
                    _comboCount = 0;
                }
            }

            // Update banner
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= dt;
            }

            // Update payout count-up
            if (_payoutHideTimer > 0f)
            {
                float speed = Mathf.Max(30f, (_payoutTarget - _payoutDisplay) * 4.5f);
                _payoutDisplay = Mathf.MoveTowards(_payoutDisplay, _payoutTarget, speed * dt);
                if (Mathf.Abs(_payoutTarget - _payoutDisplay) < 0.5f)
                {
                    _payoutDisplay = _payoutTarget;
                    _payoutHideTimer -= dt;
                }
            }
        }

        private void LateUpdate()
        {
            if (_shakeTimer <= 0f || TitleScreenController.IsTitleScreenOpen) return;
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            _shakeTimer -= Time.unscaledDeltaTime;
            float norm = Mathf.Clamp01(_shakeTimer / Mathf.Max(0.01f, _shakeDuration));
            float amp = _shakeIntensity * norm;
            _appliedShakeOffset = new Vector3(
                Random.Range(-amp, amp),
                Random.Range(-amp, amp),
                0f);
            targetCamera.transform.position += _appliedShakeOffset;

            if (_shakeTimer <= 0f)
            {
                _shakeIntensity = 0f;
                _shakeDuration = 0f;
            }
        }

        private void RestoreCameraShake()
        {
            if (_appliedShakeOffset.sqrMagnitude > 0.0000001f && targetCamera != null)
            {
                targetCamera.transform.position -= _appliedShakeOffset;
                _appliedShakeOffset = Vector3.zero;
            }
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _bannerTex = MakePillTex(480, 96, 32, 5, Color.white, new Color(0.28f, 0.14f, 0.06f, 0.95f));
            _comboTex = MakePillTex(200, 56, 24, 4, new Color(1.0f, 0.58f, 0.14f, 0.95f), new Color(0.32f, 0.15f, 0.05f, 0.95f));
            _payoutTex = MakePillTex(280, 52, 22, 4, new Color(1.0f, 0.85f, 0.18f, 0.96f), new Color(0.32f, 0.15f, 0.05f, 0.95f));
            _rippleTex = MakeRingTex(96);

            _popupStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            _popupShadowStyle = new GUIStyle(_popupStyle)
            {
                normal = { textColor = new Color(0.15f, 0.07f, 0.02f, 0.95f) }
            };

            _comboStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _bannerTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _bannerTitleShadowStyle = new GUIStyle(_bannerTitleStyle)
            {
                normal = { textColor = new Color(0.18f, 0.08f, 0.02f, 0.85f) }
            };

            _bannerSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.98f, 0.85f) }
            };

            _payoutStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.28f, 0.12f, 0.03f) }
            };
        }

        private void OnGUI()
        {
            if (TitleScreenController.IsTitleScreenOpen) return;
            EnsureStyles();

            float uiScale = Screen.height / VirtualHeight;
            float vw = Screen.width / uiScale;
            Rect safe = Screen.safeArea;
            float safeRight = Mathf.Max(14f, (Screen.width - safe.xMax) / uiScale + 8f);
            float safeBottom = Mathf.Max(10f, safe.yMin / uiScale + 6f);

            if (_cachedJpc == null) _cachedJpc = FindFirstObjectByType<JpcRushController>();
            bool isRushActive = _cachedJpc != null && _cachedJpc.IsRushActive;

            Matrix4x4 prevMatrix = GUI.matrix;
            Color prevColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));

            // 0. Tap ripple rings (visual confirmation of coin launch taps)
            for (int i = 0; i < _ripples.Count; i++)
            {
                var rp = _ripples[i];
                float norm = Mathf.Clamp01(rp.Age / rp.Duration);
                float sz = Mathf.Lerp(26f, 92f, norm);
                float alpha = (1f - norm) * 0.72f;
                GUI.color = new Color(1f, 0.92f, 0.45f, alpha);
                GUI.DrawTexture(new Rect(rp.GuiX - sz * 0.5f, rp.GuiY - sz * 0.5f, sz, sz), _rippleTex);
            }
            GUI.color = Color.white;

            // 1. Floating coin win popups
            for (int i = 0; i < _popups.Count; i++)
            {
                var p = _popups[i];
                float norm = Mathf.Clamp01(p.Age / p.Duration);
                float alpha = norm < 0.7f ? 1f : 1f - (norm - 0.7f) / 0.3f;
                float rise = norm * 62f;
                int fSize = p.Value >= 5 ? 30 : 21;

                _popupStyle.fontSize = fSize;
                _popupShadowStyle.fontSize = fSize;
                _popupStyle.normal.textColor = new Color(p.Tint.r, p.Tint.g, p.Tint.b, alpha);
                _popupShadowStyle.normal.textColor = new Color(0.15f, 0.07f, 0.02f, alpha * 0.9f);

                Rect r = new Rect(p.GuiX - 60f, p.GuiY - rise - 18f, 120f, 36f);
                GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), p.Text, _popupShadowStyle);
                GUI.Label(r, p.Text, _popupStyle);
            }

            // 2. Combo badge (right side below coin panel)
            if (_comboCount >= 3 && _comboTimer > 0f)
            {
                float alpha = Mathf.Clamp01(_comboTimer * 1.5f);
                float w = 178f * _comboPopScale;
                float h = 46f * _comboPopScale;
                Rect r = new Rect(vw - 260f - (w - 178f) * 0.5f, 345f - (h - 46f) * 0.5f, w, h);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(r, _comboTex, ScaleMode.StretchToFill);
                GUI.Label(r, $"{_comboCount} COMBO!", _comboStyle);
                GUI.color = Color.white;
            }

            // 3. Fast Payout Count-up badge (top-center normally; right-side below combo during JPC Rush so it never overlaps Rush header or monitor)
            if (_payoutHideTimer > 0f && _payoutTarget > 0)
            {
                float alpha = Mathf.Clamp01(_payoutHideTimer * 1.5f);
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 16f) * 0.03f;
                float w = 240f * pulse;
                float h = 44f * pulse;
                Rect r = isRushActive
                    ? new Rect(vw - safeRight - w - 6f, 404f - (h - 44f) * 0.5f, w, h)
                    : new Rect((vw - w) * 0.5f, 18f, w, h);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(r, _payoutTex, ScaleMode.StretchToFill);
                GUI.Label(r, $"PAYOUT  +{Mathf.RoundToInt(_payoutDisplay):N0}枚", _payoutStyle);
                GUI.color = Color.white;
            }

            // 4. Cut-in Banner (center normally; docked slim at bottom above guide bar during JPC Rush so zoomed hamster monitor is 100% clear!)
            if (_bannerTimer > 0f)
            {
                DrawCutInBanner(vw, isRushActive, safeBottom);
            }

            GUI.color = prevColor;
            GUI.matrix = prevMatrix;
        }

        private void DrawCutInBanner(float vw, bool isRushActive, float safeBottom)
        {
            float elapsed = _bannerDuration - _bannerTimer;
            float popIn = Mathf.Clamp01(elapsed / 0.18f);
            float fadeOut = Mathf.Clamp01(_bannerTimer / 0.30f);
            float scale = Mathf.Lerp(0.70f, 1.0f, Mathf.Sin(popIn * Mathf.PI * 0.5f));
            float alpha = Mathf.Min(popIn * 2f, fadeOut);

            Color tint = GetBannerTint(_bannerTheme);
            float baseW = isRushActive ? Mathf.Min(vw - 140f, 520f) : Mathf.Min(vw - 120f, 580f);
            float baseH = isRushActive ? 68f : 98f;
            float w = baseW * scale;
            float h = baseH * scale;
            float centerY = isRushActive
                ? (VirtualHeight - safeBottom - 84f)
                : (VirtualHeight * 0.34f);

            Rect r = new Rect((vw - w) * 0.5f, centerY - h * 0.5f, w, h);

            int titleFont = isRushActive ? 22 : 30;
            int subFont = isRushActive ? 14 : 17;
            _bannerTitleStyle.fontSize = titleFont;
            _bannerTitleShadowStyle.fontSize = titleFont;
            _bannerSubStyle.fontSize = subFont;

            GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTexture(r, _bannerTex, ScaleMode.StretchToFill);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            float padTop = isRushActive ? 5f : 10f;
            Rect titleR = new Rect(r.x + 12f, r.y + padTop, r.width - 24f, r.height * 0.52f);
            Rect subR = new Rect(r.x + 12f, r.y + r.height * 0.54f, r.width - 24f, r.height * 0.38f);

            GUI.Label(new Rect(titleR.x + 2f, titleR.y + 2f, titleR.width, titleR.height), _bannerTitle, _bannerTitleShadowStyle);
            GUI.Label(titleR, _bannerTitle, _bannerTitleStyle);
            if (!string.IsNullOrEmpty(_bannerSub))
            {
                GUI.Label(subR, _bannerSub, _bannerSubStyle);
            }
        }

        private static Color GetBannerTint(BannerTheme theme)
        {
            return theme switch
            {
                BannerTheme.Medium => new Color(0.24f, 0.72f, 0.96f, 0.96f),
                BannerTheme.Big => new Color(0.98f, 0.45f, 0.22f, 0.97f),
                BannerTheme.Jpc => Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.7f, 1f), 0.72f, 0.98f),
                BannerTheme.Revival => new Color(0.96f, 0.32f, 0.65f, 0.97f),
                BannerTheme.Upgrade => new Color(0.98f, 0.72f, 0.16f, 0.97f),
                BannerTheme.Mission => new Color(0.32f, 0.80f, 0.46f, 0.96f),
                _ => new Color(0.95f, 0.65f, 0.20f, 0.96f)
            };
        }

        private static Texture2D MakeRingTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = 1f - Mathf.Abs(r - 0.78f) * 6.5f;
                    float a = Mathf.Clamp01(ring);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakePillTex(int w, int h, int radius, int border, Color fill, Color borderCol)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 1f);
            float innerR = Mathf.Max(1f, r - border);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color grad = v > 0.55f ? Color.Lerp(fill, Color.white, (v - 0.55f) * 0.35f) : fill;
                for (int x = 0; x < w; x++)
                {
                    float dOut = RoundedBoxDist(x + 0.5f, y + 0.5f, w, h, r);
                    if (dOut > 1f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float a = Mathf.Clamp01(1f - dOut);
                    float dIn = RoundedBoxDist(x + 0.5f, y + 0.5f, w - border * 2f, h - border * 2f, innerR, border, border);
                    Color c = dIn > 0f ? Color.Lerp(grad, borderCol, Mathf.Clamp01(dIn)) : grad;
                    c.a *= a;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static float RoundedBoxDist(float px, float py, float w, float h, float r, float ox = 0f, float oy = 0f)
        {
            float cx = ox + w * 0.5f;
            float cy = oy + h * 0.5f;
            float dx = Mathf.Abs(px - cx) - (w * 0.5f - r);
            float dy = Mathf.Abs(py - cy) - (h * 0.5f - r);
            return Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                 + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
        }
    }
}
