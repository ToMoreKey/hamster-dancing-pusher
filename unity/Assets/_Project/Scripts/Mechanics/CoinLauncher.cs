using HamsterPusher.Audio;
using HamsterPusher.Config;
using HamsterPusher.Core;
using HamsterPusher.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HamsterPusher.Mechanics
{
    public class CoinLauncher : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CoinPhysicsConfig config;
        [SerializeField] private CoinPool coinPool;
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private ProceduralAudioManager audioManager;
        [SerializeField] private Transform nozzleVisual;
        [SerializeField] private Camera mainCamera;

        [Header("Nozzle Movement")]
        [SerializeField] private float minX = -1.7f;
        [SerializeField] private float maxX = 1.7f;
        [SerializeField] private float autoSwingSpeed = 1.6f;

        private float _swingTime;
        private float _nextLaunchTime;
        private Vector3 _originLocalPos;

        private void Awake()
        {
            _originLocalPos = transform.localPosition;
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
        }

        private void Update()
        {
            // 投入口はタップ・長押し中も止まらず常時左右へスイングし続ける（実機仕様）
            _swingTime += Time.deltaTime * autoSwingSpeed;
            float t = 0.5f + 0.5f * Mathf.Sin(_swingTime);
            SetNozzleX(Mathf.Lerp(minX, maxX, t));

            // タイトル画面表示中はコイン誤投入をブロック
            if (TitleScreenController.IsTitleScreenOpen) return;

            bool wantsFire = false;
            bool hasPointerPos = false;
            Vector2 pointerScreenPos = Vector2.zero;
            var pointer = Pointer.current;

            if (pointer != null && pointer.press.isPressed)
            {
                Vector2 screenPos = pointer.position.ReadValue();
                if (!IsBlockedByUi(screenPos))
                {
                    wantsFire = true;
                    hasPointerPos = true;
                    pointerScreenPos = screenPos;
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.isPressed)
            {
                wantsFire = true;
            }

            if (wantsFire && Time.time >= _nextLaunchTime)
            {
                if (hasPointerPos)
                {
                    GameplayJuiceManager.Instance?.SpawnTapRipple(pointerScreenPos);
                }
                TryLaunchCoin();
            }
        }

        private bool IsBlockedByUi(Vector2 screenPos)
        {
            if (PrototypeDebugHud.IsScreenPointOverHud(screenPos))
            {
                return true;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return true;
            }

            return false;
        }

        private void SetNozzleX(float x)
        {
            Vector3 pos = transform.localPosition;
            pos.x = Mathf.Clamp(x, minX, maxX);
            pos.y = _originLocalPos.y;
            pos.z = _originLocalPos.z;
            transform.localPosition = pos;
        }

        public bool TryLaunchCoin()
        {
            if (coinPool == null || config == null) return false;

            if (sessionState != null && !sessionState.TryConsumeInsertCoin(1))
            {
                return false;
            }

            Vector3 spawnPos = nozzleVisual != null ? nozzleVisual.position : transform.position;
            Quaternion spawnRot = Quaternion.Euler(
                Random.Range(86f, 94f),
                Random.Range(-6f, 6f),
                Random.Range(-15f, 15f)
            );

            Vector3 velocity = config.launchVelocity + new Vector3(
                Random.Range(-config.launchVelocityJitter, config.launchVelocityJitter),
                Random.Range(-config.launchVelocityJitter * 0.5f, config.launchVelocityJitter * 0.5f),
                Random.Range(-config.launchVelocityJitter, config.launchVelocityJitter)
            );

            Vector3 angularVelocity = new Vector3(
                Random.Range(-config.launchAngularJitter, config.launchAngularJitter),
                Random.Range(-config.launchAngularJitter, config.launchAngularJitter),
                Random.Range(-config.launchAngularJitter, config.launchAngularJitter)
            );

            coinPool.SpawnCoin(spawnPos, spawnRot, velocity, angularVelocity, isHighValue: false, startContinuous: true);
            audioManager?.PlayCoinInsert();
            _nextLaunchTime = Time.time + config.launchInterval;
            return true;
        }
    }
}
