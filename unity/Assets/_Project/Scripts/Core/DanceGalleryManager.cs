using System.Collections.Generic;
using HamsterPusher.Lottery;
using UnityEngine;

namespace HamsterPusher.Core
{
    public readonly struct GalleryEntry
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string Description;
        public readonly HamsterActorState ActorState;

        public GalleryEntry(string id, string displayName, string description, HamsterActorState actorState)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            ActorState = actorState;
        }
    }

    /// <summary>
    /// 今までに見たハムスターのダンス・決めポーズを記録し、
    /// 動画モード／イラストモード両方でいつでも鑑賞できるダンス図鑑マネージャー。
    /// </summary>
    public class DanceGalleryManager : MonoBehaviour
    {
        [SerializeField] private DanceLotteryController lotteryController;
        [SerializeField] private SaveDataManager saveDataManager;

        private static readonly GalleryEntry[] AllEntries =
        {
            new GalleryEntry("idle",   "通常待機",              "いつもの可愛いおすわり＆立ちポーズ",          HamsterActorState.Idle),
            new GalleryEntry("dance",  "ハムスターダンス",      "チャッカー通過でノリノリダンス♪",             HamsterActorState.Dancing),
            new GalleryEntry("small",  "小当たり：立ち上がり",  "ぴょこんと立ち上がってごきげん！",            HamsterActorState.PoseSmallWin),
            new GalleryEntry("medium", "中当たり：頬袋パンパン","ひまわりの種をほおばってニコニコ！",          HamsterActorState.PoseMediumWin),
            new GalleryEntry("big",    "大当たり：空中くるりん","大ジャンプからのミラクル回転＆花火！",        HamsterActorState.PoseBigWin),
            new GalleryEntry("miss",   "ハズレ：おやすみ・転ぶ","ころんと転んだりうとうとしちゃう姿",          HamsterActorState.PoseMiss),
            new GalleryEntry("jpc",    "JPC：収穫ラッシュ！",   "黄金ステージで全力フィーバーダンス！！",      HamsterActorState.PoseJpc),
        };

        private readonly HashSet<string> _unlockedIds = new HashSet<string> { "idle", "dance" };
        private HamsterActorBase _cachedActor;

        public IReadOnlyList<GalleryEntry> Entries => AllEntries;
        public int UnlockedCount => _unlockedIds.Count;
        public int TotalCount => AllEntries.Length;

        private void Start()
        {
            if (lotteryController == null) lotteryController = FindFirstObjectByType<DanceLotteryController>();
            if (lotteryController != null)
            {
                lotteryController.OnPoseRevealed += HandlePoseRevealed;
            }
        }

        private void OnDestroy()
        {
            if (lotteryController != null)
            {
                lotteryController.OnPoseRevealed -= HandlePoseRevealed;
            }
        }

        private void HandlePoseRevealed(HamsterActorState state)
        {
            for (int i = 0; i < AllEntries.Length; i++)
            {
                if (AllEntries[i].ActorState == state)
                {
                    if (_unlockedIds.Add(AllEntries[i].Id))
                    {
                        saveDataManager?.MarkDirty();
                    }
                    break;
                }
            }
        }

        public bool IsUnlocked(string id) => _unlockedIds.Contains(id);

        public void PreviewPose(HamsterActorState state)
        {
            if (_cachedActor == null) _cachedActor = FindFirstObjectByType<HamsterActorBase>();
            if (_cachedActor == null) return;
            _cachedActor.SetState(state);
        }

        public void StopPreview()
        {
            if (_cachedActor == null) _cachedActor = FindFirstObjectByType<HamsterActorBase>();
            if (_cachedActor == null) return;
            _cachedActor.SetState(HamsterActorState.Idle);
        }

        public List<string> ExportUnlockedIds() => new List<string>(_unlockedIds);

        public void ApplyLoadedUnlockedIds(List<string> ids)
        {
            _unlockedIds.Clear();
            _unlockedIds.Add("idle");
            _unlockedIds.Add("dance");
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ids[i])) _unlockedIds.Add(ids[i]);
                }
            }
        }

        public void ResetToDefaults()
        {
            _unlockedIds.Clear();
            _unlockedIds.Add("idle");
            _unlockedIds.Add("dance");
        }
    }
}
