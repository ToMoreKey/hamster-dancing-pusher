using HamsterPusher.Audio;
using HamsterPusher.Core;
using HamsterPusher.UI;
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
        [SerializeField] private ArcadeVfxManager vfxManager;
        [SerializeField] private FieldGimmickManager gimmickManager;

        private void OnTriggerEnter(Collider other)
        {
            // Check Field Ball first (never lost on SideOut; respawns at back of field)
            if (other.TryGetComponent<FieldBallEntity>(out var ball) ||
                (ball = other.GetComponentInParent<FieldBallEntity>()) != null)
            {
                if (ball.IsActiveInField)
                {
                    if (gimmickManager != null)
                    {
                        gimmickManager.HandleBallCollected(ball, zoneType == CollectorZoneType.PlayerWin);
                    }
                    else
                    {
                        var found = FindFirstObjectByType<FieldGimmickManager>();
                        found?.HandleBallCollected(ball, zoneType == CollectorZoneType.PlayerWin);
                    }
                }
                return;
            }

            if (!other.TryGetComponent<CoinEntity>(out var coin))
            {
                coin = other.GetComponentInParent<CoinEntity>();
            }

            if (coin == null || !coin.IsActiveInField) return;

            if (zoneType == CollectorZoneType.PlayerWin && sessionState != null)
            {
                sessionState.AddWonCoins(coin.Value);
                audioManager?.PlayCoinWin();
                vfxManager?.PlayWinCoinSparkle(coin.transform.position);
                GameplayJuiceManager.Instance?.NotifyCoinWon(coin.transform.position, coin.Value);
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
