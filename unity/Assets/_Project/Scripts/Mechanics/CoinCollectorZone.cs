using HamsterPusher.Audio;
using HamsterPusher.Core;
using UnityEngine;

namespace HamsterPusher.Mechanics
{
    public class CoinCollectorZone : MonoBehaviour
    {
        public enum CollectorZoneType
        {
            PlayerWin,
            SideOut
        }

        [SerializeField] private CollectorZoneType zoneType = CollectorZoneType.PlayerWin;
        [SerializeField] private CoinPool coinPool;
        [SerializeField] private GameSessionState sessionState;
        [SerializeField] private ProceduralAudioManager audioManager;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<CoinEntity>(out var coin))
            {
                coin = other.GetComponentInParent<CoinEntity>();
            }

            if (coin == null || !coin.IsActiveInField) return;

            if (zoneType == CollectorZoneType.PlayerWin && sessionState != null)
            {
                sessionState.AddWonCoins(coin.Value);
                audioManager?.PlayCoinWin();
            }

            if (coinPool != null)
            {
                coinPool.ReturnCoin(coin);
            }
            else
            {
                coin.Deactivate();
            }
        }
    }
}
