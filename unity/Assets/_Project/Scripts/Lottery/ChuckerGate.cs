using HamsterPusher.Core;
using HamsterPusher.Mechanics;
using UnityEngine;

namespace HamsterPusher.Lottery
{
    public class ChuckerGate : MonoBehaviour
    {
        [SerializeField] private int gateId = 1;
        [SerializeField] private float retriggerCooldown = 1.5f;
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private CoinPayoutShooter payoutShooter;

        [Header("M1 Prototype Test Option")]
        [Tooltip("チャッカー通過時に自動でテスト払い出しを行うか")]
        [SerializeField] private bool autoTestPayoutOnHit = false;
        [SerializeField] private int autoTestPayoutAmount = 10;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<CoinEntity>(out var coin))
            {
                coin = other.GetComponentInParent<CoinEntity>();
            }

            if (coin == null || !coin.IsActiveInField) return;
            if (!coin.TryMarkChuckerPassed(gateId, retriggerCooldown)) return;

            if (sessionState != null)
            {
                sessionState.AddLotteryStock(1);
            }

            if (autoTestPayoutOnHit && payoutShooter != null && autoTestPayoutAmount > 0)
            {
                payoutShooter.EnqueuePayout(autoTestPayoutAmount);
            }
        }
    }
}
